using DormHub.Application.Features.Contracts;
using DormHub.Application.Shared;
using DormHub.Domain.Common;
using DormHub.Domain.Entities;
using DormHub.Domain.Enums;
using FluentAssertions;
using Moq;
using Xunit;

namespace DormHub.Application.UnitTests.Contracts;

public class ContractLifecycleHandlerTests
{
    private readonly Mock<IContractRepository> _repository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IUnpaidBillChecker> _billChecker = new();
    private readonly Mock<ICurrentUser> _currentUser = new();
    private readonly Mock<IAuditLogger> _auditLogger = new();

    private readonly Student _student =
        Student.Create("0024000001", "Test Student", GenderType.Male, "IT", "0900000000", "000000000000");
    private readonly Room _room;
    private readonly Contract _contract;

    public ContractLifecycleHandlerTests()
    {
        _room = AddRoom("A-101", GenderType.Male);
        _room.IncrementOccupancy(GenderType.Male);
        _contract = Contract.Create(_student.Id, _room.Id, new DateOnly(2026, 9, 1), new DateOnly(2027, 6, 30), 0m);

        _repository.Setup(x => x.GetStudentAsync(_student.Id, It.IsAny<CancellationToken>())).ReturnsAsync(_student);
        _repository.Setup(x => x.GetContractAsync(_contract.Id, It.IsAny<CancellationToken>())).ReturnsAsync(_contract);
    }

    private Room AddRoom(string number, GenderType gender)
    {
        var room = Room.Create(Guid.NewGuid(), number, 4, gender, 1_000_000m);
        _repository.Setup(x => x.GetRoomAsync(room.Id, It.IsAny<CancellationToken>())).ReturnsAsync(room);
        return room;
    }

    private Task Terminate(bool force = false, string? reason = null) =>
        new TerminateContractCommandHandler(_repository.Object, _billChecker.Object, _currentUser.Object,
                _auditLogger.Object, _unitOfWork.Object)
            .Handle(new TerminateContractCommand(_contract.Id, force, reason), CancellationToken.None);

    private Task Transfer(Guid targetRoomId) =>
        new TransferRoomCommandHandler(_repository.Object, _unitOfWork.Object)
            .Handle(new TransferRoomCommand(_contract.Id, targetRoomId), CancellationToken.None);

    private void HasUnpaidBills() =>
        _billChecker.Setup(x => x.HasUnpaidBillsAsync(_student.Id, It.IsAny<CancellationToken>())).ReturnsAsync(true);

    [Fact]
    public async Task Renew_WhenValid_UpdatesEndDateAndSaves()
    {
        var newEnd = new DateOnly(2027, 12, 31);

        await new RenewContractCommandHandler(_repository.Object, _unitOfWork.Object)
            .Handle(new RenewContractCommand(_contract.Id, newEnd), CancellationToken.None);

        _contract.EndDate.Should().Be(newEnd);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Transfer_WhenValid_MovesStudentBetweenRooms()
    {
        var target = AddRoom("A-102", GenderType.Male);

        await Transfer(target.Id);

        _contract.RoomId.Should().Be(target.Id);
        _room.CurrentOccupancy.Should().Be(0);
        target.CurrentOccupancy.Should().Be(1);
    }

    [Fact]
    public async Task Transfer_WhenTargetGenderDiffers_ThrowsAndDoesNotSave()
    {
        var target = AddRoom("B-201", GenderType.Female);

        var act = () => Transfer(target.Id);

        await act.Should().ThrowAsync<RoomGenderMismatchException>();
        _room.CurrentOccupancy.Should().Be(1);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Terminate_WhenUnpaidBills_Throws()
    {
        HasUnpaidBills();

        var act = () => Terminate();

        await act.Should().ThrowAsync<UnpaidBillsExistException>();
        _contract.Status.Should().Be(ContractStatus.Active);
    }

    [Fact]
    public async Task Terminate_WhenForcedByManager_ThrowsForbidden()
    {
        _currentUser.Setup(x => x.Role).Returns("Manager");

        var act = () => Terminate(force: true, reason: "Test");

        (await act.Should().ThrowAsync<DomainException>())
            .Which.ErrorCode.Should().Be("FORCE_TERMINATE_FORBIDDEN");
    }

    [Fact]
    public async Task Terminate_WhenForcedByAdmin_TerminatesAndWritesAuditLog()
    {
        HasUnpaidBills();
        _currentUser.Setup(x => x.Role).Returns("Admin");

        await Terminate(force: true, reason: "Disciplinary action");

        _contract.Status.Should().Be(ContractStatus.Terminated);
        _room.CurrentOccupancy.Should().Be(0);
        _auditLogger.Verify(x => x.LogAsync("ForceTerminateContract", "Contract", _contract.Id.ToString(),
            It.IsAny<object>(), It.IsAny<CancellationToken>()), Times.Once);
    }
}

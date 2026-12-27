using DormHub.Application.Features.Contracts;
using DormHub.Application.Shared;
using DormHub.Domain.Common;
using DormHub.Domain.Entities;
using DormHub.Domain.Enums;
using FluentAssertions;
using Moq;
using Xunit;

namespace DormHub.Application.UnitTests.Contracts;

public class CreateContractCommandHandlerTests
{
    private readonly Mock<IContractRepository> _repository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();

    private readonly Student _student =
        Student.Create("0024000001", "Test Student", GenderType.Male, "IT", "0900000000", "000000000000");

    private Room SetupRoom(GenderType gender = GenderType.Male)
    {
        var room = Room.Create(Guid.NewGuid(), "A-101", 4, gender, 1_000_000m);
        _repository.Setup(x => x.GetStudentAsync(_student.Id, It.IsAny<CancellationToken>())).ReturnsAsync(_student);
        _repository.Setup(x => x.GetRoomAsync(room.Id, It.IsAny<CancellationToken>())).ReturnsAsync(room);
        return room;
    }

    private Task<Guid> Handle(Guid roomId) =>
        new CreateContractCommandHandler(_repository.Object, _unitOfWork.Object).Handle(
            new CreateContractCommand(_student.Id, roomId, new DateOnly(2026, 9, 1), new DateOnly(2027, 6, 30), 0m),
            CancellationToken.None);

    [Fact]
    public async Task Handle_WhenValid_AddsContractAndIncrementsOccupancy()
    {
        var room = SetupRoom();

        var id = await Handle(room.Id);

        id.Should().NotBeEmpty();
        room.CurrentOccupancy.Should().Be(1);
        _repository.Verify(x => x.Add(It.IsAny<Contract>()), Times.Once);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenStudentHasActiveContract_ThrowsAndDoesNotSave()
    {
        var room = SetupRoom();
        _repository.Setup(x => x.HasActiveContractAsync(_student.Id, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var act = () => Handle(room.Id);

        await act.Should().ThrowAsync<StudentAlreadyHasActiveContractException>();
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenGenderDiffers_ThrowsRoomGenderMismatchException()
    {
        var room = SetupRoom(GenderType.Female);

        var act = () => Handle(room.Id);

        await act.Should().ThrowAsync<RoomGenderMismatchException>();
    }

    [Fact]
    public async Task Handle_WhenRoomNotFound_ThrowsNotFoundException()
    {
        SetupRoom();

        var act = () => Handle(Guid.NewGuid());

        await act.Should().ThrowAsync<NotFoundException>();
    }
}

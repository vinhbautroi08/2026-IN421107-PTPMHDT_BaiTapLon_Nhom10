using DormHub.Domain.Common;
using DormHub.Domain.Entities;
using DormHub.Domain.Enums;
using FluentAssertions;
using Xunit;

namespace DormHub.Domain.UnitTests;

public class ContractDomainTests
{
    private static readonly DateOnly StartDate = new(2026, 9, 1);
    private static readonly DateOnly EndDate = new(2027, 6, 30);

    private static Contract CreateContract() =>
        Contract.Create(Guid.NewGuid(), Guid.NewGuid(), StartDate, EndDate, 1_000_000m);

    [Fact]
    public void Create_WhenEndDateBeforeStartDate_ThrowsInvalidContractPeriodException()
    {
        var act = () => Contract.Create(Guid.NewGuid(), Guid.NewGuid(), EndDate, StartDate, 0m);

        act.Should().Throw<InvalidContractPeriodException>();
    }

    [Fact]
    public void Create_WhenValid_SetsStatusToActive()
    {
        CreateContract().Status.Should().Be(ContractStatus.Active);
    }

    [Fact]
    public void Terminate_WhenAlreadyTerminated_ThrowsInvalidOperationException()
    {
        var contract = CreateContract();
        contract.Terminate(hasUnpaidBills: false);

        var act = () => contract.Terminate(hasUnpaidBills: false);

        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Terminate_WhenUnpaidBillsExist_ThrowsUnpaidBillsExistException()
    {
        var contract = CreateContract();

        var act = () => contract.Terminate(hasUnpaidBills: true);

        act.Should().Throw<UnpaidBillsExistException>();
        contract.Status.Should().Be(ContractStatus.Active);
    }

    [Fact]
    public void Terminate_WhenAdminForcesWithReason_SetsStatusToTerminated()
    {
        var contract = CreateContract();

        contract.Terminate(hasUnpaidBills: true, adminForce: true, reason: "Disciplinary action");

        contract.Status.Should().Be(ContractStatus.Terminated);
    }

    [Fact]
    public void Renew_WhenNewEndDateNotAfterCurrent_ThrowsInvalidContractPeriodException()
    {
        var contract = CreateContract();

        var act = () => contract.Renew(EndDate);

        act.Should().Throw<InvalidContractPeriodException>();
    }

    [Fact]
    public void Renew_WhenActiveAndLaterDate_UpdatesEndDate()
    {
        var contract = CreateContract();
        var newEnd = new DateOnly(2027, 12, 31);

        contract.Renew(newEnd);

        contract.EndDate.Should().Be(newEnd);
    }

    [Fact]
    public void Renew_WhenTerminated_ThrowsInvalidOperationException()
    {
        var contract = CreateContract();
        contract.Terminate(hasUnpaidBills: false);

        var act = () => contract.Renew(new DateOnly(2027, 12, 31));

        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void MoveToRoom_WhenActive_UpdatesRoomId()
    {
        var contract = CreateContract();
        var targetRoom = Guid.NewGuid();

        contract.MoveToRoom(targetRoom);

        contract.RoomId.Should().Be(targetRoom);
    }

    [Fact]
    public void MoveToRoom_WhenTerminated_ThrowsInvalidOperationException()
    {
        var contract = CreateContract();
        contract.Terminate(hasUnpaidBills: false);

        var act = () => contract.MoveToRoom(Guid.NewGuid());

        act.Should().Throw<InvalidOperationException>();
    }
}
using DormHub.Domain.Common;
using DormHub.Domain.Enums;
using DormHub.Domain.Events;

namespace DormHub.Domain.Entities;

public class Contract : BaseEntity
{
    private Contract() { }

    public string ContractCode { get; private set; } = default!;
    public Guid StudentId { get; private set; }
    public Guid RoomId { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly EndDate { get; private set; }
    public decimal DepositAmount { get; private set; }
    public ContractStatus Status { get; private set; }

    public static Contract Create(Guid studentId, Guid roomId,
                                  DateOnly startDate, DateOnly endDate, decimal depositAmount)
    {
        if (endDate <= startDate)
            throw new InvalidContractPeriodException();

        var contract = new Contract
        {
            Id = Guid.NewGuid(),
            ContractCode = $"HD-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}",
            StudentId = studentId,
            RoomId = roomId,
            StartDate = startDate,
            EndDate = endDate,
            DepositAmount = depositAmount,
            Status = ContractStatus.Active
        };

        contract.AddDomainEvent(new ContractCreatedEvent(contract.Id, studentId, roomId, endDate));
        return contract;
    }

    public void Renew(DateOnly newEndDate)
    {
        if (Status != ContractStatus.Active)
            throw new InvalidOperationException("Only active contracts can be renewed.");

        if (newEndDate <= EndDate)
            throw new InvalidContractPeriodException();

        EndDate = newEndDate;
        AddDomainEvent(new ContractRenewedEvent(Id, newEndDate));
    }

    public void MoveToRoom(Guid targetRoomId)
    {
        if (Status != ContractStatus.Active)
            throw new InvalidOperationException("Only active contracts can be transferred.");

        RoomId = targetRoomId;
        AddDomainEvent(new ContractRoomTransferredEvent(Id, targetRoomId, EndDate));
    }

    // BR-06
    public void Terminate(bool hasUnpaidBills, bool adminForce = false, string? reason = null)
    {
        if (Status != ContractStatus.Active)
            throw new InvalidOperationException("Contract is not active.");

        if (hasUnpaidBills && (!adminForce || string.IsNullOrWhiteSpace(reason)))
            throw new UnpaidBillsExistException();

        Status = ContractStatus.Terminated;
        AddDomainEvent(new ContractTerminatedEvent(Id));
    }
}
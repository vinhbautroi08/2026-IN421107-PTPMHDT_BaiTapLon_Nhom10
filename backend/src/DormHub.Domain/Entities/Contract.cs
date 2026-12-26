using System;
using System.Collections.Generic;
using System.Text;

using DormHub.Domain.Common;
using DormHub.Domain.Enums;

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

        return new Contract
        {
            Id = Guid.NewGuid(),
            ContractCode = $"HD-{DateTime.UtcNow:yyyyMMddHHmmss}",
            StudentId = studentId,
            RoomId = roomId,
            StartDate = startDate,
            EndDate = endDate,
            DepositAmount = depositAmount,
            Status = ContractStatus.Active
        };
    }

    public void Renew(DateOnly newEndDate)
    {
        if (Status != ContractStatus.Active)
            throw new InvalidOperationException("Only active contracts can be renewed.");

        if (newEndDate <= EndDate)
            throw new InvalidContractPeriodException();

        EndDate = newEndDate;
    }

    public void MoveToRoom(Guid targetRoomId)
    {
        if (Status != ContractStatus.Active)
            throw new InvalidOperationException("Only active contracts can be transferred.");

        RoomId = targetRoomId;
    }

    public void Terminate()
    {
        if (Status != ContractStatus.Active)
            throw new InvalidOperationException("Contract is not active.");

        Status = ContractStatus.Terminated;
    }
}

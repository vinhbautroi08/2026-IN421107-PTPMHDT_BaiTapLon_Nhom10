using System;
using System.Collections.Generic;
using System.Text;

namespace DormHub.Domain.Common;

public abstract class DomainException : Exception
{
    protected DomainException(string errorCode, string message) : base(message)
    {
        ErrorCode = errorCode;
    }

    public string ErrorCode { get; }
}

// BR-01
public sealed class RoomCapacityExceededException : DomainException
{
    public RoomCapacityExceededException(string roomNumber, int maxCapacity)
        : base("ROOM_CAPACITY_EXCEEDED",
               $"Room {roomNumber} has reached its maximum capacity of {maxCapacity} students.")
    {
    }
}

// BR-04
public sealed class RoomGenderMismatchException : DomainException
{
    public RoomGenderMismatchException()
        : base("ROOM_GENDER_MISMATCH", "Student gender does not match the room's gender policy.")
    {
    }
}

// BR-02
public sealed class StudentAlreadyHasActiveContractException : DomainException
{
    public StudentAlreadyHasActiveContractException()
        : base("STUDENT_ALREADY_HAS_ACTIVE_CONTRACT", "Student already has an active contract.")
    {
    }
}

// BR-06
public sealed class UnpaidBillsExistException : DomainException
{
    public UnpaidBillsExistException()
        : base("UNPAID_BILLS_EXIST", "Cannot terminate the contract while unpaid bills exist.")
    {
    }
}

public sealed class InvalidContractPeriodException : DomainException
{
    public InvalidContractPeriodException()
        : base("INVALID_CONTRACT_PERIOD", "End date must be after start date.")
    {
    }
}

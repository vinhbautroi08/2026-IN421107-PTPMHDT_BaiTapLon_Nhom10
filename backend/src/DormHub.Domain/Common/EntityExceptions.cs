namespace DormHub.Domain.Common;

// Errors used by TV2's entities, built on the group's DomainException that has ErrorKind.
public sealed class RoomCapacityExceededException(string roomNumber, int maxCapacity)
    : DomainException("ROOM_CAPACITY_EXCEEDED", $"Room {roomNumber} has reached its maximum capacity of {maxCapacity} students.", ErrorKind.Conflict);

public sealed class RoomGenderMismatchException()
    : DomainException("ROOM_GENDER_MISMATCH", "Student gender does not match the room's gender policy.", ErrorKind.Unprocessable);
public sealed class StudentAlreadyHasActiveContractException()
    : DomainException("STUDENT_ALREADY_HAS_ACTIVE_CONTRACT", "Student already has an active contract.", ErrorKind.Conflict);

public sealed class UnpaidBillsExistException()
    : DomainException("UNPAID_BILLS_EXIST", "Cannot terminate the contract while unpaid bills exist.", ErrorKind.Conflict);

public sealed class InvalidContractPeriodException()
    : DomainException("INVALID_CONTRACT_PERIOD", "End date must be after start date.", ErrorKind.BadRequest);

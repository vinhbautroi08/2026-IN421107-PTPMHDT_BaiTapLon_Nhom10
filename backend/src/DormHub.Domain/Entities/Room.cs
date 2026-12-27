using System;
using System.Collections.Generic;
using System.Text;

using DormHub.Domain.Common;
using DormHub.Domain.Enums;

namespace DormHub.Domain.Entities;

public class Room : BaseEntity
{
    private Room() { }

    public Guid BuildingId { get; private set; }
    public string RoomNumber { get; private set; } = default!;
    public int MaxCapacity { get; private set; }
    public int CurrentOccupancy { get; private set; }
    public GenderType GenderType { get; private set; }
    public decimal MonthlyRentFee { get; private set; }
    public RoomStatus Status { get; private set; }

    public static Room Create(Guid buildingId, string roomNumber, int maxCapacity,
                              GenderType genderType, decimal monthlyRentFee)
    {
        if (maxCapacity <= 0)
            throw new ArgumentOutOfRangeException(nameof(maxCapacity));

        return new Room
        {
            Id = Guid.NewGuid(),
            BuildingId = buildingId,
            RoomNumber = roomNumber,
            MaxCapacity = maxCapacity,
            GenderType = genderType,
            MonthlyRentFee = monthlyRentFee,
            CurrentOccupancy = 0,
            Status = RoomStatus.Available
        };
    }

    public bool CanAccept(GenderType gender) =>
        Status == RoomStatus.Available
        && GenderType == gender
        && CurrentOccupancy < MaxCapacity;

    // BR-01
    // BR-01, BR-04
    public void IncrementOccupancy(GenderType studentGender)
    {
        if (Status == RoomStatus.Maintenance || CurrentOccupancy >= MaxCapacity)
            throw new RoomCapacityExceededException(RoomNumber, MaxCapacity);

        if (GenderType != studentGender)
            throw new RoomGenderMismatchException();

        CurrentOccupancy++;

        if (CurrentOccupancy == MaxCapacity)
            Status = RoomStatus.Full;
    }

    public void DecrementOccupancy()
    {
        if (CurrentOccupancy == 0)
            throw new InvalidOperationException("Occupancy cannot be negative.");

        CurrentOccupancy--;
        if (Status == RoomStatus.Full)
            Status = RoomStatus.Available;
    }

    public void SetStatus(RoomStatus status) => Status = status;

    public void Update(int maxCapacity, decimal monthlyRentFee)
    {
        // Không được giảm sức chứa xuống dưới số người đang ở
        if (maxCapacity < CurrentOccupancy)
            throw new RoomCapacityExceededException(RoomNumber, maxCapacity);

        MaxCapacity = maxCapacity;
        MonthlyRentFee = monthlyRentFee;
        if (Status != RoomStatus.Maintenance)
            Status = CurrentOccupancy == MaxCapacity ? RoomStatus.Full : RoomStatus.Available;
    }
}

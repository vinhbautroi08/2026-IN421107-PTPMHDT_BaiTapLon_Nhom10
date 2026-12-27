using System;
using System.Collections.Generic;
using System.Text;

using DormHub.Domain.Common;
using DormHub.Domain.Entities;
using DormHub.Domain.Enums;
using FluentAssertions;
using Xunit;

namespace DormHub.Domain.UnitTests;

public class RoomDomainTests
{
    [Fact]
    public void IncrementOccupancy_WhenRoomIsFull_ThrowsRoomCapacityExceededException()
    {
        var room = Room.Create(Guid.NewGuid(), "A-101", 1, GenderType.Male, 1_000_000m);
        room.IncrementOccupancy();

        var act = () => room.IncrementOccupancy();

        act.Should().Throw<RoomCapacityExceededException>()
           .Which.ErrorCode.Should().Be("ROOM_CAPACITY_EXCEEDED");
    }

    [Fact]
    public void IncrementOccupancy_WhenLastSlotTaken_SetsStatusToFull()
    {
        var room = Room.Create(Guid.NewGuid(), "A-102", 2, GenderType.Male, 1_000_000m);

        room.IncrementOccupancy();
        room.IncrementOccupancy();

        room.Status.Should().Be(RoomStatus.Full);
    }

    [Fact]
    public void CanAccept_WhenGenderDiffers_ReturnsFalse()
    {
        var room = Room.Create(Guid.NewGuid(), "B-201", 4, GenderType.Female, 1_000_000m);

        room.CanAccept(GenderType.Male).Should().BeFalse();
    }

    [Fact]
    public void IncrementOccupancy_WhenRoomInMaintenance_ThrowsRoomCapacityExceededException()
    {
        var room = Room.Create(Guid.NewGuid(), "C-301", 4, GenderType.Male, 1_000_000m);
        room.SetStatus(RoomStatus.Maintenance);

        var act = () => room.IncrementOccupancy();

        act.Should().Throw<RoomCapacityExceededException>();

    }

    [Fact]
    public void DecrementOccupancy_WhenRoomWasFull_SetsStatusToAvailable()
    {
        var room = Room.Create(Guid.NewGuid(), "D-401", 1, GenderType.Male, 1_000_000m);
        room.IncrementOccupancy();

        room.DecrementOccupancy();

        room.Status.Should().Be(RoomStatus.Available);
        room.CurrentOccupancy.Should().Be(0);
    }

    [Fact]
    public void DecrementOccupancy_WhenOccupancyIsZero_ThrowsInvalidOperationException()
    {
        var room = Room.Create(Guid.NewGuid(), "D-402", 2, GenderType.Male, 1_000_000m);

        var act = () => room.DecrementOccupancy();

        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void CanAccept_WhenGenderMatchesAndRoomHasSpace_ReturnsTrue()
    {
        var room = Room.Create(Guid.NewGuid(), "D-403", 2, GenderType.Female, 1_000_000m);

        room.CanAccept(GenderType.Female).Should().BeTrue();
    }
}
using DormHub.Domain.Common;
using DormHub.Domain.Entities;
using DormHub.Domain.Enums;
using FluentAssertions;
using Xunit;

namespace DormHub.Domain.UnitTests;

public class RoomDomainTests
{
    private static Room CreateRoom(int capacity, GenderType gender = GenderType.Male) =>
        Room.Create(Guid.NewGuid(), "A-101", capacity, gender, 1_000_000m);

    [Fact]
    public void IncrementOccupancy_WhenRoomIsFull_ThrowsRoomCapacityExceededException()
    {
        var room = CreateRoom(1);
        room.IncrementOccupancy(GenderType.Male);

        var act = () => room.IncrementOccupancy(GenderType.Male);

        act.Should().Throw<RoomCapacityExceededException>()
           .Which.ErrorCode.Should().Be("ROOM_CAPACITY_EXCEEDED");
    }

    [Fact]
    public void IncrementOccupancy_WhenLastSlotTaken_SetsStatusToFull()
    {
        var room = CreateRoom(2);

        room.IncrementOccupancy(GenderType.Male);
        room.IncrementOccupancy(GenderType.Male);

        room.Status.Should().Be(RoomStatus.Full);
    }

    [Fact]
    public void IncrementOccupancy_WhenRoomInMaintenance_ThrowsRoomCapacityExceededException()
    {
        var room = CreateRoom(4);
        room.SetStatus(RoomStatus.Maintenance);

        var act = () => room.IncrementOccupancy(GenderType.Male);

        act.Should().Throw<RoomCapacityExceededException>();
    }

    [Fact]
    public void IncrementOccupancy_WhenGenderDiffers_ThrowsRoomGenderMismatchException()
    {
        var room = CreateRoom(4, GenderType.Female);

        var act = () => room.IncrementOccupancy(GenderType.Male);

        act.Should().Throw<RoomGenderMismatchException>();
        room.CurrentOccupancy.Should().Be(0);
    }

    [Fact]
    public void DecrementOccupancy_WhenRoomWasFull_SetsStatusToAvailable()
    {
        var room = CreateRoom(1);
        room.IncrementOccupancy(GenderType.Male);

        room.DecrementOccupancy();

        room.Status.Should().Be(RoomStatus.Available);
        room.CurrentOccupancy.Should().Be(0);
    }

    [Fact]
    public void DecrementOccupancy_WhenOccupancyIsZero_ThrowsInvalidOperationException()
    {
        var room = CreateRoom(2);

        var act = () => room.DecrementOccupancy();

        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void CanAccept_WhenGenderDiffers_ReturnsFalse()
    {
        var room = CreateRoom(4, GenderType.Female);

        room.CanAccept(GenderType.Male).Should().BeFalse();
    }

    [Fact]
    public void CanAccept_WhenGenderMatchesAndRoomHasSpace_ReturnsTrue()
    {
        var room = CreateRoom(2, GenderType.Female);

        room.CanAccept(GenderType.Female).Should().BeTrue();
    }
}
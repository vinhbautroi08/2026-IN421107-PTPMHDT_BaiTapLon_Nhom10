using Xunit;
using DormHub.Domain.Billing;

namespace DormHub.UnitTests.Billing;

public class UtilityMeterReadingTests
{
    private static readonly Guid RoomId = Guid.NewGuid();
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly DateTime Now = new(2026, 3, 1, 8, 0, 0, DateTimeKind.Utc);
    private static readonly BillingMonth February = BillingMonth.Parse("2026-02");

    [Fact]
    public void Create_ValidIndexes_ComputesUsage()
    {
        var reading = UtilityMeterReading.Create(RoomId, February, 100, 250, 10, 35, UserId, Now);

        Assert.Equal(150, reading.ElectricUsage);
        Assert.Equal(25, reading.WaterUsage);
    }

    [Fact]
    public void Create_NewIndexEqualsOldIndex_UsageIsZero()
    {
        var reading = UtilityMeterReading.Create(RoomId, February, 100, 100, 10, 10, UserId, Now);

        Assert.Equal(0, reading.ElectricUsage);
    }

    [Fact]
    public void Create_ElectricNewLessThanOld_ThrowsInvalidMeterReading()
    {
        var ex = Assert.Throws<InvalidMeterReadingException>(
            () => UtilityMeterReading.Create(RoomId, February, 100, 99, 10, 12, UserId, Now));

        Assert.Equal("INVALID_METER_READING", ex.ErrorCode);
    }

    [Fact]
    public void Create_WaterNewLessThanOld_ThrowsInvalidMeterReading()
    {
        Assert.Throws<InvalidMeterReadingException>(
            () => UtilityMeterReading.Create(RoomId, February, 100, 120, 10, 9, UserId, Now));
    }

    [Fact]
    public void Create_NegativeIndex_ThrowsInvalidMeterReading()
    {
        Assert.Throws<InvalidMeterReadingException>(
            () => UtilityMeterReading.Create(RoomId, February, -1, 5, 0, 1, UserId, Now));
    }
}
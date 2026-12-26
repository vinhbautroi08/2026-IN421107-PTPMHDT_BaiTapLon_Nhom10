using Xunit;
using DormHub.Application.Billing;
using DormHub.Application.Shared;
using DormHub.Domain.Billing;

namespace DormHub.UnitTests.Billing;

public class MeterReadingServiceTests
{
    [Fact]
    public async Task RecordAsync_FirstReadingWithoutOldIndexes_ThrowsInvalidMeterReading()
    {
        var f = new MeterReadingFixture();

        await Assert.ThrowsAsync<InvalidMeterReadingException>(
            () => f.Readings.RecordAsync(new RecordMeterReadingCommand(f.RoomId, "2026-01", 120, 40)));
    }

    [Fact]
    public async Task RecordAsync_FirstReadingWithOldIndexes_Succeeds()
    {
        var f = new MeterReadingFixture();

        var result = await f.Readings.RecordAsync(new RecordMeterReadingCommand(f.RoomId, "2026-01", 120, 40, 100, 30));

        Assert.Equal(20, result.ElectricUsage);
        Assert.Equal(10, result.WaterUsage);
    }

    [Fact]
    public async Task RecordAsync_SecondReading_UsesThePreviousNewIndexAsTheOldIndex()
    {
        var f = new MeterReadingFixture();
        await f.Readings.RecordAsync(new RecordMeterReadingCommand(f.RoomId, "2026-01", 120, 40, 100, 30));

        var result = await f.Readings.RecordAsync(new RecordMeterReadingCommand(f.RoomId, "2026-02", 270, 65));

        Assert.Equal(120, result.ElectricOldIndex);
        Assert.Equal(40, result.WaterOldIndex);
        Assert.Equal(150, result.ElectricUsage);
        Assert.Equal(25, result.WaterUsage);
    }

    [Fact]
    public async Task RecordAsync_SamePeriodTwice_ThrowsDuplicateBillPeriod()
    {
        var f = new MeterReadingFixture();
        await f.RecordFebruaryReadingAsync();

        var ex = await Assert.ThrowsAsync<DuplicateBillPeriodException>(
            () => f.Readings.RecordAsync(new RecordMeterReadingCommand(f.RoomId, "2026-02", 300, 70)));

        Assert.Equal("DUPLICATE_BILL_PERIOD", ex.ErrorCode);
    }

    [Fact]
    public async Task RecordAsync_NewIndexLowerThanPreviousReading_ThrowsInvalidMeterReading()
    {
        var f = new MeterReadingFixture();
        await f.RecordFebruaryReadingAsync();

        await Assert.ThrowsAsync<InvalidMeterReadingException>(
            () => f.Readings.RecordAsync(new RecordMeterReadingCommand(f.RoomId, "2026-03", 200, 30)));
    }

    [Fact]
    public async Task RecordAsync_UnknownRoom_ThrowsNotFound()
    {
        var f = new MeterReadingFixture();

        var ex = await Assert.ThrowsAsync<NotFoundException>(
            () => f.Readings.RecordAsync(new RecordMeterReadingCommand(Guid.NewGuid(), "2026-02", 1, 1, 0, 0)));

        Assert.Equal("ROOM_NOT_FOUND", ex.ErrorCode);
    }

    [Fact]
    public async Task RecordAsync_BadMonthText_ThrowsInvalidBillingMonth()
    {
        var f = new MeterReadingFixture();

        await Assert.ThrowsAsync<InvalidBillingMonthException>(
            () => f.Readings.RecordAsync(new RecordMeterReadingCommand(f.RoomId, "Feb-2026", 1, 1, 0, 0)));
    }

    [Fact]
    public async Task RecordAsync_ValidReading_SavesOnce()
    {
        var f = new MeterReadingFixture();

        await f.RecordFebruaryReadingAsync();

        Assert.Equal(1, f.UnitOfWork.SaveCount);
        Assert.Single(f.ReadingRepository.Items);
    }
}

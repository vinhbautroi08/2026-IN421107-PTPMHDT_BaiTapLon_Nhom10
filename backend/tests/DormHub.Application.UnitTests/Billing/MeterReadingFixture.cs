using DormHub.Application.Billing;
using DormHub.Domain.Billing;

namespace DormHub.UnitTests.Billing;

/// <summary>Wires MeterReadingService with the fakes (used by the meter reading tests and by BillingFixture).</summary>
public class MeterReadingFixture
{
    public Guid RoomId { get; } = Guid.NewGuid();
    public Guid StudentA { get; } = Guid.NewGuid();
    public Guid StudentB { get; } = Guid.NewGuid();
    public Guid StudentC { get; } = Guid.NewGuid();

    public FakeCurrentUser User { get; } = new();
    public FakeTimeProvider Time { get; } = new();
    public FakeAuditLogger Audit { get; } = new();
    public FakeUnitOfWork UnitOfWork { get; } = new();
    public FakeReadingRepository ReadingRepository { get; } = new();
    public FakeResidencyLookup Residency { get; }

    public MeterReadingService Readings { get; }

    public MeterReadingFixture(bool noResidents = false)
    {
        Residency = new FakeResidencyLookup(RoomId, StudentA, StudentB, StudentC, noResidents);
        Readings = new MeterReadingService(ReadingRepository, Residency, UnitOfWork, User, Time);
    }

    /// <summary>Records the February 2026 reading: electric 100 -> 250 (150 kWh), water 0 -> 25 (25 m3).</summary>
    public Task<MeterReadingResult> RecordFebruaryReadingAsync() =>
        Readings.RecordAsync(new RecordMeterReadingCommand(RoomId, "2026-02", 250, 25, 100, 0));
}

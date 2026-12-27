namespace DormHub.Domain.Billing;

/// <summary>Monthly meter reading of one room. One record per (RoomId, BillingMonth) (BR-05).</summary>
public class UtilityMeterReading
{
    public Guid Id { get; private set; }
    public Guid RoomId { get; private set; }
    public BillingMonth BillingMonth { get; private set; }
    public int ElectricOld { get; private set; }
    public int ElectricNew { get; private set; }
    public int WaterOld { get; private set; }
    public int WaterNew { get; private set; }
    public Guid RecordedByUserId { get; private set; }
    public DateTime RecordedAt { get; private set; }

    public int ElectricUsage => ElectricNew - ElectricOld;
    public int WaterUsage => WaterNew - WaterOld;

    private UtilityMeterReading() { }   // required by the ORM

    public static UtilityMeterReading Create(
        Guid roomId, BillingMonth billingMonth,
        int electricOld, int electricNew, int waterOld, int waterNew,
        Guid recordedByUserId, DateTime recordedAtUtc)
    {
        if (roomId == Guid.Empty)
            throw new ArgumentException("RoomId is required.", nameof(roomId));

        var reading = new UtilityMeterReading
        {
            Id = Guid.NewGuid(),
            RoomId = roomId,
            BillingMonth = billingMonth,
            ElectricOld = electricOld,
            ElectricNew = electricNew,
            WaterOld = waterOld,
            WaterNew = waterNew,
            RecordedByUserId = recordedByUserId,
            RecordedAt = recordedAtUtc
        };
        reading.ValidateReadings();
        return reading;
    }

    /// <summary>BR-05: new index must be greater than or equal to the old index.</summary>
    public void ValidateReadings()
    {
        if (ElectricOld < 0 || WaterOld < 0 || ElectricNew < 0 || WaterNew < 0)
            throw new InvalidMeterReadingException("Meter indexes cannot be negative.");
        if (ElectricNew < ElectricOld)
            throw new InvalidMeterReadingException(
                $"Electric new index ({ElectricNew}) must be greater than or equal to the old index ({ElectricOld}).");
        if (WaterNew < WaterOld)
            throw new InvalidMeterReadingException(
                $"Water new index ({WaterNew}) must be greater than or equal to the old index ({WaterOld}).");
    }
}
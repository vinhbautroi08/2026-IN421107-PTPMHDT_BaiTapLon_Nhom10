using DormHub.Domain.Billing;

namespace DormHub.Application.Billing;

public interface IUtilityMeterReadingRepository
{
    Task<UtilityMeterReading?> GetAsync(Guid roomId, BillingMonth month, CancellationToken ct = default);

    /// <summary>The most recent reading of the room that is strictly before the given month.</summary>
    Task<UtilityMeterReading?> GetLatestBeforeAsync(Guid roomId, BillingMonth month, CancellationToken ct = default);

    Task AddAsync(UtilityMeterReading reading, CancellationToken ct = default);
}

public interface IUtilityBillRepository
{
    Task<bool> ExistsAsync(Guid roomId, BillingMonth month, CancellationToken ct = default);

    /// <summary>Loads the bill together with its shares and payments.</summary>
    Task<UtilityBill?> GetByIdAsync(Guid id, CancellationToken ct = default);

    Task AddAsync(UtilityBill bill, CancellationToken ct = default);

    /// <summary>Used by TV2 for BR-06 (a contract cannot be terminated while the student still owes money).</summary>
    Task<bool> StudentHasOutstandingBalanceAsync(Guid studentId, CancellationToken ct = default);

    /// <summary>Bills that are not fully paid and whose DueDate is before <paramref name="today"/>.</summary>
    Task<IReadOnlyList<UtilityBill>> ListUnsettledPastDueAsync(DateOnly today, CancellationToken ct = default);
}

public interface ITariffRateRepository
{
    /// <summary>The tiers of the newest tariff whose EffectiveFrom is on or before <paramref name="asOf"/>.</summary>
    Task<IReadOnlyList<TariffRate>> GetEffectiveTiersAsync(UtilityType type, DateOnly asOf, CancellationToken ct = default);

    Task<bool> ExistsAsync(UtilityType type, DateOnly effectiveFrom, CancellationToken ct = default);

    Task AddRangeAsync(IEnumerable<TariffRate> tiers, CancellationToken ct = default);

    /// <summary>All tiers (optionally of one utility type), newest tariff first.</summary>
    Task<IReadOnlyList<TariffRate>> ListAsync(UtilityType? type, CancellationToken ct = default);
}

public sealed record ResidencyRecord(Guid StudentId, DateOnly StartDate, DateOnly EndDate);

/// <summary>
/// Read-only lookups into modules owned by TV2 (rooms, students, contracts).
/// Implementation: query Contract/Room/Student in Infrastructure, or ask TV2 to expose these methods.
/// </summary>
public interface IResidencyLookup
{
    Task<string?> GetRoomNumberAsync(Guid roomId, CancellationToken ct = default);

    /// <summary>Contracts of the room that overlap the billing month (Active, Expired or Terminated).</summary>
    Task<IReadOnlyList<ResidencyRecord>> GetResidentsAsync(Guid roomId, BillingMonth month, CancellationToken ct = default);

    Task<IReadOnlyDictionary<Guid, string>> GetStudentNamesAsync(IEnumerable<Guid> studentIds, CancellationToken ct = default);
}

public sealed record ReceiptLine(string StudentName, int DaysStayed, decimal ShareAmount, decimal PenaltyAmount, decimal PaidAmount);

public sealed record ReceiptModel(
    Guid BillId, string RoomNumber, string BillingMonth, DateOnly DueDate,
    decimal ElectricAmount, decimal WaterAmount, decimal PenaltyAmount, decimal TotalAmount,
    IReadOnlyList<ReceiptLine> Lines, IReadOnlyList<string> ReceiptNumbers, DateTime GeneratedAt);

/// <summary>Port implemented by ReceiptPdfGenerator in the Infrastructure layer.</summary>
public interface IReceiptPdfGenerator
{
    byte[] Generate(ReceiptModel model);
}

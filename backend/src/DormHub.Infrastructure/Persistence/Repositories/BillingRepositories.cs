using DormHub.Application.Billing;
using DormHub.Domain.Billing;
using Microsoft.EntityFrameworkCore;

namespace DormHub.Infrastructure.Persistence.Repositories;

// Replace DormHubDbContext with the name of TV1's DbContext and add these DbSets to it:
//   public DbSet<UtilityMeterReading> UtilityMeterReadings => Set<UtilityMeterReading>();
//   public DbSet<UtilityBill> UtilityBills => Set<UtilityBill>();
//   public DbSet<StudentBillShare> StudentBillShares => Set<StudentBillShare>();
//   public DbSet<Payment> Payments => Set<Payment>();
//   public DbSet<TariffRate> TariffRates => Set<TariffRate>();
// and in OnModelCreating: modelBuilder.ApplyConfigurationsFromAssembly(typeof(DormHubDbContext).Assembly);

public class UtilityMeterReadingRepository(DormHubDbContext db) : IUtilityMeterReadingRepository
{
    public Task<UtilityMeterReading?> GetAsync(Guid roomId, BillingMonth month, CancellationToken ct = default) =>
        db.UtilityMeterReadings.AsNoTracking()
            .FirstOrDefaultAsync(r => r.RoomId == roomId && r.BillingMonth == month, ct);

    public async Task<UtilityMeterReading?> GetLatestBeforeAsync(Guid roomId, BillingMonth month, CancellationToken ct = default)
    {
        // A room has at most 12 readings per year, so comparing the months in memory is cheap and avoids translating "<" on a value object.
        var readings = await db.UtilityMeterReadings.AsNoTracking().Where(r => r.RoomId == roomId).ToListAsync(ct);
        return readings.Where(r => r.BillingMonth < month).MaxBy(r => r.BillingMonth);
    }

    public async Task AddAsync(UtilityMeterReading reading, CancellationToken ct = default) =>
        await db.UtilityMeterReadings.AddAsync(reading, ct);
}

public class UtilityBillRepository(DormHubDbContext db) : IUtilityBillRepository
{
    public Task<bool> ExistsAsync(Guid roomId, BillingMonth month, CancellationToken ct = default) =>
        db.UtilityBills.AnyAsync(b => b.RoomId == roomId && b.BillingMonth == month, ct);

    public Task<UtilityBill?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        db.UtilityBills.Include(b => b.Shares).Include(b => b.Payments).FirstOrDefaultAsync(b => b.Id == id, ct);

    public async Task AddAsync(UtilityBill bill, CancellationToken ct = default) =>
        await db.UtilityBills.AddAsync(bill, ct);

    public Task<bool> StudentHasOutstandingBalanceAsync(Guid studentId, CancellationToken ct = default) =>
        db.StudentBillShares.AnyAsync(s => s.StudentId == studentId && s.ShareAmount + s.PenaltyAmount - s.PaidAmount > 0, ct);

    public async Task<IReadOnlyList<UtilityBill>> ListUnsettledPastDueAsync(DateOnly today, CancellationToken ct = default) =>
        await db.UtilityBills.Include(b => b.Shares)
            .Where(b => b.Status != BillStatus.Paid && b.DueDate < today)
            .ToListAsync(ct);
}

public class TariffRateRepository(DormHubDbContext db) : ITariffRateRepository
{
    public async Task<IReadOnlyList<TariffRate>> GetEffectiveTiersAsync(UtilityType type, DateOnly asOf, CancellationToken ct = default)
    {
        var newest = await db.TariffRates
            .Where(t => t.UtilityType == type && t.EffectiveFrom <= asOf)
            .MaxAsync(t => (DateOnly?)t.EffectiveFrom, ct);

        if (newest is null) return Array.Empty<TariffRate>();

        return await db.TariffRates.AsNoTracking()
            .Where(t => t.UtilityType == type && t.EffectiveFrom == newest)
            .OrderBy(t => t.TierOrder)
            .ToListAsync(ct);
    }

    public Task<bool> ExistsAsync(UtilityType type, DateOnly effectiveFrom, CancellationToken ct = default) =>
        db.TariffRates.AnyAsync(t => t.UtilityType == type && t.EffectiveFrom == effectiveFrom, ct);

    public async Task AddRangeAsync(IEnumerable<TariffRate> tiers, CancellationToken ct = default) =>
        await db.TariffRates.AddRangeAsync(tiers, ct);

    public async Task<IReadOnlyList<TariffRate>> ListAsync(UtilityType? type, CancellationToken ct = default) =>
        await db.TariffRates.AsNoTracking()
            .Where(t => type == null || t.UtilityType == type)
            .OrderByDescending(t => t.EffectiveFrom).ThenBy(t => t.UtilityType).ThenBy(t => t.TierOrder)
            .ToListAsync(ct);
}

using DormHub.Application.Billing;
using DormHub.Application.Features.Utilities.Queries;
using DormHub.Domain.Billing;
using Microsoft.EntityFrameworkCore;

namespace DormHub.Infrastructure.Persistence.Repositories;

public class UtilityReadRepository(DormHubDbContext db) : IUtilityReadRepository
{
    public async Task<IReadOnlyList<MeterReadingResult>> GetReadingsAsync(Guid? roomId, string? billingMonth, CancellationToken ct)
    {
        var query = db.UtilityMeterReadings.AsNoTracking();
        if (roomId is not null) query = query.Where(r => r.RoomId == roomId);
        if (!string.IsNullOrEmpty(billingMonth))
        {
            var month = BillingMonth.Parse(billingMonth);
            query = query.Where(r => r.BillingMonth == month);
        }
        var rows = await query.ToListAsync(ct);
        return rows.OrderByDescending(r => r.BillingMonth)
            .Select(r => new MeterReadingResult(r.Id, r.RoomId, r.BillingMonth.ToString(),
                r.ElectricOld, r.ElectricNew, r.ElectricUsage, r.WaterOld, r.WaterNew, r.WaterUsage))
            .ToList();
    }

    public async Task<IReadOnlyList<UtilityBillDto>> GetBillsAsync(Guid? roomId, string? billingMonth, Guid? studentId, CancellationToken ct)
    {
        var query = db.UtilityBills.AsNoTracking().Include(b => b.Shares).AsQueryable();
        if (roomId is not null) query = query.Where(b => b.RoomId == roomId);
        if (studentId is not null) query = query.Where(b => b.Shares.Any(s => s.StudentId == studentId));
        if (!string.IsNullOrEmpty(billingMonth))
        {
            var month = BillingMonth.Parse(billingMonth);
            query = query.Where(b => b.BillingMonth == month);
        }
        var bills = await query.ToListAsync(ct);
        return bills.OrderByDescending(b => b.BillingMonth)
            .Select(b => new UtilityBillDto(b.Id, b.RoomId, b.BillingMonth.ToString(),
                b.ElectricAmount, b.WaterAmount, b.PenaltyAmount, b.TotalAmount, b.PaidAmount, b.DueDate, b.Status.ToString(),
                b.Shares.Select(s => new BillShareDto(s.StudentId, s.DaysStayed, s.ShareAmount, s.PenaltyAmount, s.PaidAmount, s.Balance)).ToList()))
            .ToList();
    }
}

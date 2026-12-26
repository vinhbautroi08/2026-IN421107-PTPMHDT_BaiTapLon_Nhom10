using DormHub.Application.Common;
using DormHub.Domain.Entities;
using DormHub.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace DormHub.Infrastructure.Persistence;

public class GateRepository(DormHubDbContext db) : IGateRepository
{
    public Task<GatePassQr?> FindQrAsync(Guid qrId, CancellationToken ct) =>
        db.GatePassQrs.FirstOrDefaultAsync(x => x.Id == qrId, ct);

    public async Task<IReadOnlyList<GatePassQr>> GetUnrevokedQrsAsync(Guid contractId, CancellationToken ct) =>
        await db.GatePassQrs.Where(x => x.ContractId == contractId && !x.IsRevoked).ToListAsync(ct);

    public Task<ContractGateInfo?> GetContractInfoAsync(Guid contractId, CancellationToken ct) =>
        Info(db.Contracts.Where(c => c.Id == contractId)).FirstOrDefaultAsync(ct);

    public Task<ContractGateInfo?> GetActiveContractByUserAsync(Guid userId, CancellationToken ct) =>
        Info(db.Contracts.Where(c => c.Status == ContractStatus.Active
                && db.Students.Any(s => s.Id == c.StudentId && s.UserId == userId)))
            .FirstOrDefaultAsync(ct);

    private IQueryable<ContractGateInfo> Info(IQueryable<Contract> contracts) =>
        from c in contracts.AsNoTracking()
        join s in db.Students on c.StudentId equals s.Id
        join r in db.Rooms on c.RoomId equals r.Id
        join b in db.Buildings on r.BuildingId equals b.Id
        select new ContractGateInfo(c.Id, s.UserId, s.StudentCode, s.FullName, b.Name, r.RoomNumber,
            b.CurfewTime, c.EndDate, c.Status == ContractStatus.Active);

    public async Task<PagedResult<GateLogDto>> GetLogsAsync(
        Guid? studentUserId, bool lateOnly, int page, int pageSize, CancellationToken ct)
    {
        var query =
            from l in db.GateAccessLogs.AsNoTracking()
            join q in db.GatePassQrs on l.GatePassQrId equals q.Id
            join c in db.Contracts on q.ContractId equals c.Id
            join s in db.Students on c.StudentId equals s.Id
            join r in db.Rooms on c.RoomId equals r.Id
            where (studentUserId == null || s.UserId == studentUserId) && (!lateOnly || l.IsLateCurfew)
            select new { l, s.StudentCode, s.FullName, r.RoomNumber };

        var total = await query.CountAsync(ct);
        var rows = await query.OrderByDescending(x => x.l.ScannedAt)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        var items = rows.Select(x => new GateLogDto(x.l.Id, x.StudentCode, x.FullName, x.RoomNumber,
            x.l.Direction, x.l.ScannedAt, x.l.IsLateCurfew)).ToList();
        return new PagedResult<GateLogDto>(items, total, page, pageSize);
    }

    public void AddQr(GatePassQr qr) => db.GatePassQrs.Add(qr);
    public void AddLog(GateAccessLog log) => db.GateAccessLogs.Add(log);

    public async Task SaveChangesAsync(CancellationToken ct)
    {
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException ex) { throw new ConcurrencyConflictException(ex); }
    }
}

public class DashboardReader(DormHubDbContext db) : IDashboardReader
{
    public async Task<IReadOnlyList<RoomStat>> GetRoomsAsync(CancellationToken ct) =>
        await (from r in db.Rooms.AsNoTracking()
               join b in db.Buildings on r.BuildingId equals b.Id
               select new RoomStat(b.Name, r.MaxCapacity, r.CurrentOccupancy)).ToListAsync(ct);

    public async Task<IReadOnlyList<BillStat>> GetBillsAsync(string fromMonth, CancellationToken ct) =>
        await db.UtilityBills.AsNoTracking()
            .Where(x => string.Compare(x.BillingMonth, fromMonth) >= 0)
            .Select(x => new BillStat(x.BillingMonth, x.TotalAmount, x.PaidAmount)).ToListAsync(ct);

    public async Task<IReadOnlyList<LateEntry>> GetLateEntriesAsync(DateTime sinceUtc, CancellationToken ct) =>
        await (from l in db.GateAccessLogs.AsNoTracking()
               join q in db.GatePassQrs on l.GatePassQrId equals q.Id
               join c in db.Contracts on q.ContractId equals c.Id
               join s in db.Students on c.StudentId equals s.Id
               where l.IsLateCurfew && l.ScannedAt >= sinceUtc
               select new LateEntry(s.StudentCode, s.FullName, l.ScannedAt)).ToListAsync(ct);
}

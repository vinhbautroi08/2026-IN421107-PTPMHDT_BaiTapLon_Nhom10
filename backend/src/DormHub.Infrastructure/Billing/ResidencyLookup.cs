using DormHub.Domain.Entities;
using DormHub.Domain.Enums;
using DormHub.Infrastructure.Persistence;
using DormHub.Application.Billing;
using DormHub.Domain.Billing;
using Microsoft.EntityFrameworkCore;

namespace DormHub.Infrastructure.Billing;

// TEMPLATE: Rooms, Contracts and Students belong to TV2. Rename the properties below to match TV2's entities.
// Needed from TV2: Contract.RoomId, StudentId, StartDate, EndDate, Status, and a date for early termination (for example TerminatedAt).
public class ResidencyLookup(DormHubDbContext db) : IResidencyLookup
{
    public Task<string?> GetRoomNumberAsync(Guid roomId, CancellationToken ct = default) =>
        db.Rooms.AsNoTracking().Where(r => r.Id == roomId).Select(r => r.RoomNumber).FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<ResidencyRecord>> GetResidentsAsync(Guid roomId, BillingMonth month, CancellationToken ct = default)
    {
        var first = month.FirstDay;
        var last = month.LastDay;

        // A contract counts when its period overlaps the billing month.
        return await db.Contracts.AsNoTracking()
            .Where(c => c.RoomId == roomId && c.StartDate <= last && c.EndDate >= first)
            .Select(c => new ResidencyRecord(c.StudentId, c.StartDate, c.EndDate))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyDictionary<Guid, string>> GetStudentNamesAsync(IEnumerable<Guid> studentIds, CancellationToken ct = default)
    {
        var ids = studentIds.ToList();
        return await db.Students.AsNoTracking()
            .Where(s => ids.Contains(s.Id))
            .ToDictionaryAsync(s => s.Id, s => s.FullName, ct);
    }
}

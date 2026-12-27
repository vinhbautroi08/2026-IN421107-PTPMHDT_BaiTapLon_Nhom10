using DormHub.Application.Features.Catalog;
using DormHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DormHub.Infrastructure.Persistence.Repositories;

public sealed class CatalogMaintenance(DormHubDbContext db) : ICatalogMaintenance
{
    public Task<Building?> GetBuildingAsync(Guid id, CancellationToken ct) =>
        db.Buildings.FirstOrDefaultAsync(x => x.Id == id, ct);
    public Task<Room?> GetRoomAsync(Guid id, CancellationToken ct) =>
        db.Rooms.FirstOrDefaultAsync(x => x.Id == id, ct);
    public Task<Student?> GetStudentAsync(Guid id, CancellationToken ct) =>
        db.Students.FirstOrDefaultAsync(x => x.Id == id, ct);
    public Task<bool> BuildingHasRoomsAsync(Guid buildingId, CancellationToken ct) =>
        db.Rooms.AnyAsync(x => x.BuildingId == buildingId, ct);
    public Task<bool> RoomHasContractsAsync(Guid roomId, CancellationToken ct) =>
        db.Contracts.AnyAsync(x => x.RoomId == roomId, ct);
    public Task<bool> StudentHasContractsAsync(Guid studentId, CancellationToken ct) =>
        db.Contracts.AnyAsync(x => x.StudentId == studentId, ct);
    public void Remove(object entity) => db.Remove(entity);
}

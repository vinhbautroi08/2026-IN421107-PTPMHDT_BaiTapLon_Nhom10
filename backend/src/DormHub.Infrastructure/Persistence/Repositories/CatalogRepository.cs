using DormHub.Application.Common;
using DormHub.Application.Features.Buildings;
using DormHub.Application.Features.Catalog;
using DormHub.Application.Features.Rooms;
using DormHub.Application.Features.Students;
using DormHub.Domain.Entities;
using DormHub.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace DormHub.Infrastructure.Persistence.Repositories;

public sealed class CatalogRepository(DormHubDbContext db) : ICatalogRepository
{
    public Task<bool> BuildingCodeExistsAsync(string code, CancellationToken ct) =>
        db.Buildings.AnyAsync(x => x.Code == code, ct);

    public Task<Building?> GetBuildingAsync(Guid id, CancellationToken ct) =>
        db.Buildings.FirstOrDefaultAsync(x => x.Id == id, ct);

    public Task<bool> RoomNumberExistsAsync(Guid buildingId, string roomNumber, CancellationToken ct) =>
        db.Rooms.AnyAsync(x => x.BuildingId == buildingId && x.RoomNumber == roomNumber, ct);

    public Task<Room?> GetRoomAsync(Guid id, CancellationToken ct) =>
        db.Rooms.FirstOrDefaultAsync(x => x.Id == id, ct);

    public Task<bool> StudentCodeExistsAsync(string studentCode, CancellationToken ct) =>
        db.Students.AnyAsync(x => x.StudentCode == studentCode, ct);

    public void Add(Building building) => db.Buildings.Add(building);
    public void Add(Room room) => db.Rooms.Add(room);
    public void Add(Student student) => db.Students.Add(student);

    public async Task<IReadOnlyList<BuildingDto>> ListBuildingsAsync(CancellationToken ct) =>
        await db.Buildings.AsNoTracking()
            .OrderBy(x => x.Code)
            .Select(x => new BuildingDto(x.Id, x.Code, x.Name, x.GenderPolicy, x.CurfewTime))
            .ToListAsync(ct);

    public async Task<PagedResult<RoomDto>> ListAvailableRoomsAsync(GetAvailableRoomsQuery query, CancellationToken ct)
    {
        var rooms = db.Rooms.AsNoTracking()
            .Where(x => x.Status == RoomStatus.Available && x.CurrentOccupancy < x.MaxCapacity);

        if (query.BuildingId is { } buildingId) rooms = rooms.Where(x => x.BuildingId == buildingId);
        if (query.Gender is { } gender) rooms = rooms.Where(x => x.GenderType == gender);
        if (query.MinCapacity is { } capacity) rooms = rooms.Where(x => x.MaxCapacity >= capacity);
        if (query.MinRent is { } min) rooms = rooms.Where(x => x.MonthlyRentFee >= min);
        if (query.MaxRent is { } max) rooms = rooms.Where(x => x.MonthlyRentFee <= max);

        var total = await rooms.CountAsync(ct);
        var page = rooms.OrderBy(x => x.RoomNumber).ThenBy(x => x.Id)
            .Skip((query.Page - 1) * query.PageSize).Take(query.PageSize);
        var items = await ToDto(page).ToListAsync(ct);
        return new PagedResult<RoomDto>(items, total, query.Page, query.PageSize);
    }

    public Task<RoomDto?> GetRoomDetailAsync(Guid id, CancellationToken ct) =>
        ToDto(db.Rooms.AsNoTracking().Where(x => x.Id == id)).FirstOrDefaultAsync(ct)!;

    public async Task<PagedResult<StudentDto>> ListStudentsAsync(GetStudentsQuery query, CancellationToken ct)
    {
        var students = db.Students.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            students = students.Where(x => x.StudentCode.Contains(search) || x.FullName.Contains(search));
        }

        var total = await students.CountAsync(ct);
        var items = await students.OrderBy(x => x.StudentCode)
            .Skip((query.Page - 1) * query.PageSize).Take(query.PageSize)
            .Select(x => new StudentDto(x.Id, x.StudentCode, x.FullName, x.Gender, x.Faculty, x.Phone))
            .ToListAsync(ct);
        return new PagedResult<StudentDto>(items, total, query.Page, query.PageSize);
    }

    private IQueryable<RoomDto> ToDto(IQueryable<Room> rooms) =>
        from r in rooms
        join b in db.Buildings on r.BuildingId equals b.Id
        select new RoomDto(r.Id, r.BuildingId, b.Name, r.RoomNumber, r.MaxCapacity,
            r.CurrentOccupancy, r.GenderType, r.MonthlyRentFee, r.Status);
}

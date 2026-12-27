using DormHub.Application.Common;
using DormHub.Application.Features.Buildings;
using DormHub.Application.Features.Rooms;
using DormHub.Application.Features.Students;
using DormHub.Domain.Entities;

namespace DormHub.Application.Features.Catalog;

public interface ICatalogRepository
{
    Task<bool> BuildingCodeExistsAsync(string code, CancellationToken ct);
    Task<Building?> GetBuildingAsync(Guid id, CancellationToken ct);
    Task<bool> RoomNumberExistsAsync(Guid buildingId, string roomNumber, CancellationToken ct);
    Task<Room?> GetRoomAsync(Guid id, CancellationToken ct);
    Task<bool> StudentCodeExistsAsync(string studentCode, CancellationToken ct);

    void Add(Building building);
    void Add(Room room);
    void Add(Student student);

    Task<IReadOnlyList<BuildingDto>> ListBuildingsAsync(CancellationToken ct);
    Task<PagedResult<RoomDto>> ListAvailableRoomsAsync(GetAvailableRoomsQuery query, CancellationToken ct);
    Task<RoomDto?> GetRoomDetailAsync(Guid id, CancellationToken ct);
    Task<PagedResult<StudentDto>> ListStudentsAsync(GetStudentsQuery query, CancellationToken ct);
}

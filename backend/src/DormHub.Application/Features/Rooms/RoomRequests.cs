using DormHub.Application.Common;
using DormHub.Application.Features.Catalog;
using DormHub.Application.Shared;
using DormHub.Domain.Common;
using DormHub.Domain.Entities;
using DormHub.Domain.Enums;
using FluentValidation;
using MediatR;

namespace DormHub.Application.Features.Rooms;

public sealed record RoomDto(Guid Id, Guid BuildingId, string BuildingName, string RoomNumber,
    int MaxCapacity, int CurrentOccupancy, GenderType GenderType, decimal MonthlyRentFee, RoomStatus Status);

public sealed record CreateRoomCommand(Guid BuildingId, string RoomNumber, int MaxCapacity, decimal MonthlyRentFee)
    : IRequest<Guid>;

public sealed record UpdateRoomStatusCommand(Guid RoomId, RoomStatus Status) : IRequest;

public sealed record GetAvailableRoomsQuery(Guid? BuildingId = null, GenderType? Gender = null,
    int? MinCapacity = null, decimal? MinRent = null, decimal? MaxRent = null, int Page = 1, int PageSize = 10)
    : IRequest<PagedResult<RoomDto>>;

public sealed record GetRoomDetailQuery(Guid RoomId) : IRequest<RoomDto>;

public sealed class CreateRoomCommandValidator : AbstractValidator<CreateRoomCommand>
{
    public CreateRoomCommandValidator()
    {
        RuleFor(x => x.BuildingId).NotEmpty();
        RuleFor(x => x.RoomNumber).NotEmpty().MaximumLength(20);
        RuleFor(x => x.MaxCapacity).InclusiveBetween(1, 20);
        RuleFor(x => x.MonthlyRentFee).GreaterThanOrEqualTo(0);
    }
}

public sealed class UpdateRoomStatusCommandValidator : AbstractValidator<UpdateRoomStatusCommand>
{
    public UpdateRoomStatusCommandValidator()
    {
        RuleFor(x => x.RoomId).NotEmpty();
        RuleFor(x => x.Status).IsInEnum();
    }
}

public sealed class GetAvailableRoomsQueryValidator : AbstractValidator<GetAvailableRoomsQuery>
{
    public GetAvailableRoomsQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
    }
}

public sealed class CreateRoomCommandHandler(ICatalogRepository repository, IUnitOfWork unitOfWork)
    : IRequestHandler<CreateRoomCommand, Guid>
{
    public async Task<Guid> Handle(CreateRoomCommand request, CancellationToken ct)
    {
        var building = await repository.GetBuildingAsync(request.BuildingId, ct)
            ?? throw new NotFoundException("BUILDING_NOT_FOUND", "Building was not found.");

        var roomNumber = request.RoomNumber.Trim();
        if (await repository.RoomNumberExistsAsync(building.Id, roomNumber, ct))
            throw new DomainException("ROOM_NUMBER_EXISTS", "Room number already exists.", ErrorKind.Conflict);

        // Giới tính của phòng lấy theo tòa nhà
        var room = Room.Create(building.Id, roomNumber, request.MaxCapacity,
            building.GenderPolicy, request.MonthlyRentFee);
        repository.Add(room);
        await unitOfWork.SaveChangesAsync(ct);
        return room.Id;
    }
}

public sealed class UpdateRoomStatusCommandHandler(ICatalogRepository repository, IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateRoomStatusCommand>
{
    public async Task Handle(UpdateRoomStatusCommand request, CancellationToken ct)
    {
        var room = await repository.GetRoomAsync(request.RoomId, ct)
            ?? throw new NotFoundException("ROOM_NOT_FOUND", "Room was not found.");

        // Trạng thái Full phải khớp với sĩ số thực tế
        var isFull = room.CurrentOccupancy >= room.MaxCapacity;
        if ((request.Status == RoomStatus.Full && !isFull) || (request.Status == RoomStatus.Available && isFull))
            throw new DomainException("INVALID_ROOM_STATUS", "Status does not match occupancy.", ErrorKind.Conflict);

        room.SetStatus(request.Status);
        await unitOfWork.SaveChangesAsync(ct);
    }
}

public sealed class GetAvailableRoomsQueryHandler(ICatalogRepository repository)
    : IRequestHandler<GetAvailableRoomsQuery, PagedResult<RoomDto>>
{
    public Task<PagedResult<RoomDto>> Handle(GetAvailableRoomsQuery request, CancellationToken ct) =>
        repository.ListAvailableRoomsAsync(request, ct);
}

public sealed class GetRoomDetailQueryHandler(ICatalogRepository repository)
    : IRequestHandler<GetRoomDetailQuery, RoomDto>
{
    public async Task<RoomDto> Handle(GetRoomDetailQuery request, CancellationToken ct) =>
        await repository.GetRoomDetailAsync(request.RoomId, ct)
            ?? throw new NotFoundException("ROOM_NOT_FOUND", "Room was not found.");
}

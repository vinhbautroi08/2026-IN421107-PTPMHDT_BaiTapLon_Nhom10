using DormHub.Application.Shared;
using DormHub.Domain.Common;
using DormHub.Domain.Entities;
using FluentValidation;
using MediatR;

namespace DormHub.Application.Features.Catalog;

public interface ICatalogMaintenance
{
    Task<Building?> GetBuildingAsync(Guid id, CancellationToken ct);
    Task<Room?> GetRoomAsync(Guid id, CancellationToken ct);
    Task<Student?> GetStudentAsync(Guid id, CancellationToken ct);
    Task<bool> BuildingHasRoomsAsync(Guid buildingId, CancellationToken ct);
    Task<bool> RoomHasContractsAsync(Guid roomId, CancellationToken ct);
    Task<bool> StudentHasContractsAsync(Guid studentId, CancellationToken ct);
    void Remove(object entity);
}

public sealed record UpdateBuildingCommand(Guid Id, string Name, TimeOnly CurfewTime) : IRequest;
public sealed record UpdateRoomCommand(Guid Id, int MaxCapacity, decimal MonthlyRentFee) : IRequest;
public sealed record UpdateStudentCommand(Guid Id, string FullName, string Faculty, string Phone) : IRequest;
public sealed record DeleteBuildingCommand(Guid Id) : IRequest;
public sealed record DeleteRoomCommand(Guid Id) : IRequest;
public sealed record DeleteStudentCommand(Guid Id) : IRequest;

public sealed class UpdateBuildingValidator : AbstractValidator<UpdateBuildingCommand>
{
    public UpdateBuildingValidator() => RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
}

public sealed class UpdateRoomValidator : AbstractValidator<UpdateRoomCommand>
{
    public UpdateRoomValidator()
    {
        RuleFor(x => x.MaxCapacity).InclusiveBetween(1, 20);
        RuleFor(x => x.MonthlyRentFee).GreaterThanOrEqualTo(0);
    }
}

public sealed class UpdateStudentValidator : AbstractValidator<UpdateStudentCommand>
{
    public UpdateStudentValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Faculty).NotEmpty();
        RuleFor(x => x.Phone).NotEmpty().Matches(@"^0\d{9}$");
    }
}

public sealed class CatalogMaintenanceHandler(ICatalogMaintenance repository, IUnitOfWork unitOfWork) :
    IRequestHandler<UpdateBuildingCommand>, IRequestHandler<UpdateRoomCommand>,
    IRequestHandler<UpdateStudentCommand>, IRequestHandler<DeleteBuildingCommand>,
    IRequestHandler<DeleteRoomCommand>, IRequestHandler<DeleteStudentCommand>
{
    public async Task Handle(UpdateBuildingCommand r, CancellationToken ct)
    {
        (await FindBuilding(r.Id, ct)).Update(r.Name.Trim(), r.CurfewTime);
        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task Handle(UpdateRoomCommand r, CancellationToken ct)
    {
        (await FindRoom(r.Id, ct)).Update(r.MaxCapacity, r.MonthlyRentFee);
        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task Handle(UpdateStudentCommand r, CancellationToken ct)
    {
        (await FindStudent(r.Id, ct)).Update(r.FullName.Trim(), r.Faculty.Trim(), r.Phone);
        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task Handle(DeleteBuildingCommand r, CancellationToken ct)
    {
        var building = await FindBuilding(r.Id, ct);
        if (await repository.BuildingHasRoomsAsync(r.Id, ct)) throw InUse("Building still has rooms.");
        await Delete(building, ct);
    }

    public async Task Handle(DeleteRoomCommand r, CancellationToken ct)
    {
        var room = await FindRoom(r.Id, ct);
        if (await repository.RoomHasContractsAsync(r.Id, ct)) throw InUse("Room has contracts.");
        await Delete(room, ct);
    }

    public async Task Handle(DeleteStudentCommand r, CancellationToken ct)
    {
        var student = await FindStudent(r.Id, ct);
        if (await repository.StudentHasContractsAsync(r.Id, ct)) throw InUse("Student has contracts.");
        await Delete(student, ct);
    }

    private async Task Delete(object entity, CancellationToken ct)
    {
        repository.Remove(entity);
        await unitOfWork.SaveChangesAsync(ct);
    }

    private static DomainException InUse(string message) => new("RESOURCE_IN_USE", message, ErrorKind.Conflict);

    private async Task<Building> FindBuilding(Guid id, CancellationToken ct) =>
        await repository.GetBuildingAsync(id, ct)
            ?? throw new NotFoundException("BUILDING_NOT_FOUND", "Building was not found.");

    private async Task<Room> FindRoom(Guid id, CancellationToken ct) =>
        await repository.GetRoomAsync(id, ct)
            ?? throw new NotFoundException("ROOM_NOT_FOUND", "Room was not found.");

    private async Task<Student> FindStudent(Guid id, CancellationToken ct) =>
        await repository.GetStudentAsync(id, ct)
            ?? throw new NotFoundException("STUDENT_NOT_FOUND", "Student was not found.");
}

using DormHub.Application.Features.Catalog;
using DormHub.Application.Shared;
using DormHub.Domain.Common;
using DormHub.Domain.Entities;
using DormHub.Domain.Enums;
using FluentValidation;
using MediatR;

namespace DormHub.Application.Features.Buildings;

public sealed record BuildingDto(Guid Id, string Code, string Name, GenderType GenderPolicy, TimeOnly CurfewTime);

public sealed record CreateBuildingCommand(string Code, string Name, GenderType GenderPolicy, TimeOnly CurfewTime)
    : IRequest<Guid>;

public sealed record GetBuildingsQuery : IRequest<IReadOnlyList<BuildingDto>>;

public sealed class CreateBuildingCommandValidator : AbstractValidator<CreateBuildingCommand>
{
    public CreateBuildingCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(20);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.GenderPolicy).IsInEnum();
    }
}

public sealed class CreateBuildingCommandHandler(ICatalogRepository repository, IUnitOfWork unitOfWork)
    : IRequestHandler<CreateBuildingCommand, Guid>
{
    public async Task<Guid> Handle(CreateBuildingCommand request, CancellationToken ct)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        if (await repository.BuildingCodeExistsAsync(code, ct))
            throw new DomainException("BUILDING_CODE_EXISTS", "Building code already exists.", ErrorKind.Conflict);

        var building = Building.Create(code, request.Name.Trim(), request.GenderPolicy, request.CurfewTime);
        repository.Add(building);
        await unitOfWork.SaveChangesAsync(ct);
        return building.Id;
    }
}

public sealed class GetBuildingsQueryHandler(ICatalogRepository repository)
    : IRequestHandler<GetBuildingsQuery, IReadOnlyList<BuildingDto>>
{
    public Task<IReadOnlyList<BuildingDto>> Handle(GetBuildingsQuery request, CancellationToken ct) =>
        repository.ListBuildingsAsync(ct);
}

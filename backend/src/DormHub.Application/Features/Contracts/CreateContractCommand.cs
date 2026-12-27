using MediatR;

namespace DormHub.Application.Features.Contracts;

public sealed record CreateContractCommand(
    Guid StudentId,
    Guid RoomId,
    DateOnly StartDate,
    DateOnly EndDate,
    decimal DepositAmount) : IRequest<Guid>;

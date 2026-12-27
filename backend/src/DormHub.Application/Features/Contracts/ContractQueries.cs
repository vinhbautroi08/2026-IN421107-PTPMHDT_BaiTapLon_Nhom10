using DormHub.Application.Common;
using DormHub.Application.Shared;
using DormHub.Domain.Common;
using DormHub.Domain.Enums;
using FluentValidation;
using MediatR;

namespace DormHub.Application.Features.Contracts;

public sealed record ContractDto(Guid Id, string ContractCode, Guid StudentId, string StudentCode,
    string StudentName, Guid RoomId, string RoomNumber, DateOnly StartDate, DateOnly EndDate,
    decimal DepositAmount, ContractStatus Status);

public sealed record GetContractsQuery(ContractStatus? Status = null, Guid? RoomId = null,
    int Page = 1, int PageSize = 10) : IRequest<PagedResult<ContractDto>>;

public sealed record GetContractByIdQuery(Guid ContractId) : IRequest<ContractDto>;

public sealed record GetMyActiveContractQuery : IRequest<ContractDto>;

public interface IContractReader
{
    Task<PagedResult<ContractDto>> ListAsync(GetContractsQuery query, CancellationToken ct);
    Task<ContractDto?> GetByIdAsync(Guid contractId, CancellationToken ct);
    Task<ContractDto?> GetActiveByStudentAsync(Guid studentId, CancellationToken ct);
}

public sealed class GetContractsQueryValidator : AbstractValidator<GetContractsQuery>
{
    public GetContractsQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
    }
}

public sealed class GetContractsQueryHandler(IContractReader reader)
    : IRequestHandler<GetContractsQuery, PagedResult<ContractDto>>
{
    public Task<PagedResult<ContractDto>> Handle(GetContractsQuery request, CancellationToken ct) =>
        reader.ListAsync(request, ct);
}

public sealed class GetContractByIdQueryHandler(IContractReader reader, ICurrentUser currentUser)
    : IRequestHandler<GetContractByIdQuery, ContractDto>
{
    public async Task<ContractDto> Handle(GetContractByIdQuery request, CancellationToken ct)
    {
        var contract = await reader.GetByIdAsync(request.ContractId, ct)
            ?? throw new NotFoundException("CONTRACT_NOT_FOUND", "Contract was not found.");

        // NFR-01: chỉ Admin, Manager hoặc chính sinh viên đó được xem (chống IDOR)
        var isStaff = currentUser.Role is "Admin" or "Manager";
        if (!isStaff && currentUser.StudentId != contract.StudentId)
            throw new DomainException("CONTRACT_FORBIDDEN", "You cannot view this contract.", ErrorKind.Forbidden);

        return contract;
    }
}

public sealed class GetMyActiveContractQueryHandler(IContractReader reader, ICurrentUser currentUser)
    : IRequestHandler<GetMyActiveContractQuery, ContractDto>
{
    public async Task<ContractDto> Handle(GetMyActiveContractQuery request, CancellationToken ct)
    {
        var studentId = currentUser.StudentId
            ?? throw new DomainException("NOT_A_STUDENT", "Only students have their own contract.", ErrorKind.Forbidden);

        return await reader.GetActiveByStudentAsync(studentId, ct)
            ?? throw new NotFoundException("CONTRACT_NOT_FOUND", "No active contract.");
    }
}

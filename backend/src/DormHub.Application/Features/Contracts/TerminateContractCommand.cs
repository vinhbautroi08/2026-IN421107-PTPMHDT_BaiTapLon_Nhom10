using DormHub.Application.Shared;
using DormHub.Domain.Common;
using FluentValidation;
using MediatR;

namespace DormHub.Application.Features.Contracts;

public sealed record TerminateContractCommand(Guid ContractId, bool Force = false, string? Reason = null) : IRequest;

public sealed class TerminateContractCommandValidator : AbstractValidator<TerminateContractCommand>
{
    public TerminateContractCommandValidator()
    {
        RuleFor(x => x.ContractId).NotEmpty();
        RuleFor(x => x.Reason).NotEmpty().When(x => x.Force);
        RuleFor(x => x.Reason).MaximumLength(500);
    }
}

public sealed class TerminateContractCommandHandler(
    IContractRepository repository,
    IUnpaidBillChecker billChecker,
    ICurrentUser currentUser,
    IAuditLogger auditLogger,
    IUnitOfWork unitOfWork)
    : IRequestHandler<TerminateContractCommand>
{
    public async Task Handle(TerminateContractCommand request, CancellationToken ct)
    {
        if (request.Force && currentUser.Role != "Admin")
            throw new DomainException("FORCE_TERMINATE_FORBIDDEN",
                "Only Admin can force terminate a contract.", ErrorKind.Forbidden);

        var contract = await repository.GetActiveContractAsync(request.ContractId, ct);
        var room = await repository.GetExistingRoomAsync(contract.RoomId, ct);
        var hasUnpaidBills = await billChecker.HasUnpaidBillsAsync(contract.StudentId, ct);

        // BR-06
        contract.Terminate(hasUnpaidBills, request.Force, request.Reason);
        room.DecrementOccupancy();

        await unitOfWork.SaveChangesAsync(ct);

        if (request.Force && hasUnpaidBills)
            await auditLogger.LogAsync("ForceTerminateContract", "Contract",
                contract.Id.ToString(), new { request.Reason }, ct);
    }
}

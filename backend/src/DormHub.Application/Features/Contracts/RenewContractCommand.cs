using DormHub.Application.Shared;
using FluentValidation;
using MediatR;

namespace DormHub.Application.Features.Contracts;

public sealed record RenewContractCommand(Guid ContractId, DateOnly NewEndDate) : IRequest;

public sealed class RenewContractCommandValidator : AbstractValidator<RenewContractCommand>
{
    public RenewContractCommandValidator()
    {
        RuleFor(x => x.ContractId).NotEmpty();
        RuleFor(x => x.NewEndDate).NotEmpty();
    }
}

public sealed class RenewContractCommandHandler(IContractRepository repository, IUnitOfWork unitOfWork)
    : IRequestHandler<RenewContractCommand>
{
    public async Task Handle(RenewContractCommand request, CancellationToken ct)
    {
        var contract = await repository.GetActiveContractAsync(request.ContractId, ct);

        contract.Renew(request.NewEndDate);

        await unitOfWork.SaveChangesAsync(ct);
    }
}

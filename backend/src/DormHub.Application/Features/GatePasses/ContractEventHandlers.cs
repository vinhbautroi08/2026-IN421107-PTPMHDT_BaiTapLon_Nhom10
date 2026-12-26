using DormHub.Application.Common;
using DormHub.Application.Features.Contracts;
using MediatR;

namespace DormHub.Application.Features.GatePasses;

// BR-03: QR luôn đồng bộ với hợp đồng
public class IssueQrOnContractCreated(QrIssuer issuer) : INotificationHandler<ContractCreatedEvent>
{
    public Task Handle(ContractCreatedEvent e, CancellationToken ct) => issuer.ReissueAsync(e.ContractId, e.EndDate, ct);
}

public class SyncQrOnContractRenewed(IGateRepository repository) : INotificationHandler<ContractRenewedEvent>
{
    public async Task Handle(ContractRenewedEvent e, CancellationToken ct)
    {
        foreach (var qr in await repository.GetUnrevokedQrsAsync(e.ContractId, ct)) qr.SyncExpiry(e.NewEndDate);
        await repository.SaveChangesAsync(ct);
    }
}

public class RevokeQrOnContractTerminated(QrIssuer issuer) : INotificationHandler<ContractTerminatedEvent>
{
    public Task Handle(ContractTerminatedEvent e, CancellationToken ct) => issuer.RevokeAllAsync(e.ContractId, ct);
}

public class ReissueQrOnRoomTransferred(QrIssuer issuer) : INotificationHandler<ContractRoomTransferredEvent>
{
    public Task Handle(ContractRoomTransferredEvent e, CancellationToken ct) => issuer.ReissueAsync(e.ContractId, e.EndDate, ct);
}

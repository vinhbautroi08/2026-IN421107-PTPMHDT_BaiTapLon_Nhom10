using DormHub.Domain.Entities;

namespace DormHub.Application.Common;

/// <summary>Thu hồi mọi QR cũ của hợp đồng rồi cấp một QR mới.</summary>
public class QrIssuer(IGateRepository repository, IQrTokenGenerator generator)
{
    public async Task RevokeAllAsync(Guid contractId, CancellationToken ct)
    {
        foreach (var qr in await repository.GetUnrevokedQrsAsync(contractId, ct)) qr.Revoke();
        await repository.SaveChangesAsync(ct);
    }

    public async Task<GatePassQr> ReissueAsync(Guid contractId, DateOnly endDate, CancellationToken ct)
    {
        // Lưu việc thu hồi trước để không vi phạm unique index "mỗi hợp đồng 1 QR còn hiệu lực"
        await RevokeAllAsync(contractId, ct);
        var id = Guid.NewGuid();
        var (payload, signature) = generator.Generate(id, contractId);
        var qr = new GatePassQr(id, contractId, payload, signature, endDate);
        repository.AddQr(qr);
        await repository.SaveChangesAsync(ct);
        return qr;
    }
}

using DormHub.Domain.Common;
using DormHub.Domain.Enums;

namespace DormHub.Domain.Entities;

public class GatePassQr
{
    public const int PassbackWindowSeconds = 60;

    public Guid Id { get; private set; }
    public Guid ContractId { get; private set; }
    public string TokenPayload { get; private set; } = "";
    public string SignatureHash { get; private set; } = "";
    public DateTime ExpiresAt { get; private set; }
    public bool IsRevoked { get; private set; }
    public DateTime? LastInAt { get; private set; }
    public DateTime? LastOutAt { get; private set; }

    private GatePassQr() { }

    public GatePassQr(Guid id, Guid contractId, string payload, string signature, DateOnly contractEndDate)
    {
        Id = id;
        ContractId = contractId;
        TokenPayload = payload;
        SignatureHash = signature;
        SyncExpiry(contractEndDate);
    }

    public string Token => $"{TokenPayload}.{SignatureHash}";
    public bool IsValid(DateTime utcNow) => !IsRevoked && utcNow < ExpiresAt;
    public void Revoke() => IsRevoked = true;
    public void SyncExpiry(DateOnly contractEndDate) => ExpiresAt = VietnamTime.EndOfDayUtc(contractEndDate);

    /// <summary>BR-03 + BR-07. Ghi nhận lượt quét nếu hợp lệ.</summary>
    public void RegisterScan(GateDirection direction, DateTime utcNow)
    {
        if (!IsValid(utcNow))
            throw DomainException.QrExpiredOrRevoked(IsRevoked ? "Mã QR đã bị thu hồi." : "Mã QR đã hết hạn.");

        var last = direction == GateDirection.In ? LastInAt : LastOutAt;
        if (last is not null && utcNow - last.Value < TimeSpan.FromSeconds(PassbackWindowSeconds))
            throw DomainException.PassbackViolation();

        if (direction == GateDirection.In) LastInAt = utcNow;
        else LastOutAt = utcNow;
    }
}

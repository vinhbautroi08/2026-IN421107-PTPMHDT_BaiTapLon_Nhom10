using System.Security.Cryptography;
using System.Text;
using DormHub.Application.Common;

namespace DormHub.Infrastructure.Security;

/// <summary>Token = base64url("qrId:contractId") + "." + base64url(HMACSHA256(payload)).
/// Hạn dùng lưu trong DB nên gia hạn hợp đồng không phải đổi ảnh QR.</summary>
public class HmacQrTokenGenerator : IQrTokenGenerator
{
    private readonly byte[] _key;

    public HmacQrTokenGenerator(string secret)
    {
        if (string.IsNullOrWhiteSpace(secret) || Encoding.UTF8.GetByteCount(secret) < 32)
            throw new InvalidOperationException("Qr:HmacSecret phải dài ít nhất 32 byte.");
        _key = Encoding.UTF8.GetBytes(secret);
    }

    public (string Payload, string Signature) Generate(Guid qrId, Guid contractId)
    {
        var payload = Encode(Encoding.UTF8.GetBytes($"{qrId:N}:{contractId:N}"));
        return (payload, Sign(payload));
    }

    public bool TryVerify(string token, out Guid qrId)
    {
        qrId = Guid.Empty;
        var parts = token.Split('.');
        if (parts.Length != 2) return false;

        // So sánh thời gian hằng số để chống timing attack
        if (!CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(Sign(parts[0])), Encoding.UTF8.GetBytes(parts[1])))
            return false;

        var ids = Encoding.UTF8.GetString(Decode(parts[0])).Split(':');
        return ids.Length == 2 && Guid.TryParseExact(ids[0], "N", out qrId);
    }

    private string Sign(string payload) => Encode(HMACSHA256.HashData(_key, Encoding.UTF8.GetBytes(payload)));

    private static string Encode(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static byte[] Decode(string value)
    {
        var s = value.Replace('-', '+').Replace('_', '/');
        return Convert.FromBase64String(s.PadRight(s.Length + (4 - s.Length % 4) % 4, '='));
    }
}

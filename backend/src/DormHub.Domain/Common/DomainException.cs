namespace DormHub.Domain.Common;

public enum ErrorKind { BadRequest, Forbidden, NotFound, Conflict, TooManyRequests, Unprocessable }

public class DomainException(string errorCode, string message, ErrorKind kind) : Exception(message)
{
    public string ErrorCode { get; } = errorCode;
    public ErrorKind Kind { get; } = kind;

    public static DomainException QrExpiredOrRevoked(string detail) =>
        new("QR_EXPIRED_OR_REVOKED", detail, ErrorKind.Forbidden);
    public static DomainException QrInvalid() =>
        new("QR_INVALID_SIGNATURE", "Mã QR không hợp lệ hoặc đã bị sửa đổi.", ErrorKind.Forbidden);
    public static DomainException PassbackViolation() =>
        new("QR_PASSBACK_VIOLATION", "Mã QR vừa được quét cùng hướng, vui lòng chờ đủ 60 giây.", ErrorKind.TooManyRequests);
}
namespace DormHub.Domain.Common;

/// <summary>Dùng offset cố định +07:00 để kết quả không phụ thuộc múi giờ của máy chạy.</summary>
public static class VietnamTime
{
    public static readonly TimeSpan Offset = TimeSpan.FromHours(7);

    public static DateTime ToLocal(DateTime utc) => DateTime.SpecifyKind(utc + Offset, DateTimeKind.Unspecified);

    /// <summary>Thời điểm UTC ứng với hết ngày (00:00 ngày kế tiếp, giờ Việt Nam).</summary>
    public static DateTime EndOfDayUtc(DateOnly date) =>
        DateTime.SpecifyKind(date.AddDays(1).ToDateTime(TimeOnly.MinValue) - Offset, DateTimeKind.Utc);
}

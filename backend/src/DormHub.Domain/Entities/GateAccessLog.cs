using DormHub.Domain.Common;
using DormHub.Domain.Enums;

namespace DormHub.Domain.Entities;

public class GateAccessLog
{
    private static readonly TimeOnly CurfewEnds = new(5, 0);

    public Guid Id { get; private set; }
    public Guid GatePassQrId { get; private set; }
    public Guid GuardUserId { get; private set; }
    public GateDirection Direction { get; private set; }
    public DateTime ScannedAt { get; private set; }
    public bool IsLateCurfew { get; private set; }

    private GateAccessLog() { }

    public GateAccessLog(Guid qrId, Guid guardUserId, GateDirection direction, DateTime utcNow, TimeOnly curfew)
    {
        Id = Guid.NewGuid();
        GatePassQrId = qrId;
        GuardUserId = guardUserId;
        Direction = direction;
        ScannedAt = utcNow;
        IsLateCurfew = direction == GateDirection.In && IsAfterCurfew(utcNow, curfew);
    }

    /// <summary>Trễ giờ: sau giờ giới nghiêm (buổi tối) cho tới trước 05:00 sáng, giờ Việt Nam.</summary>
    public static bool IsAfterCurfew(DateTime utcNow, TimeOnly curfew)
    {
        var time = TimeOnly.FromDateTime(VietnamTime.ToLocal(utcNow));
        return time > curfew || time < CurfewEnds;
    }
}

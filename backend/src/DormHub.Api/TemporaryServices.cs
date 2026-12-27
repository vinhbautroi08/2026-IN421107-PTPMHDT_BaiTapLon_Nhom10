using DormHub.Application.Features.Contracts;
using DormHub.Application.Shared;

namespace DormHub.Api;

// TẠM: thay bằng AuditLog của TV1
public sealed class LogAuditLogger(ILogger<LogAuditLogger> logger) : IAuditLogger
{
    public Task LogAsync(string action, string entityName, string entityId, object? details = null,
        CancellationToken ct = default)
    {
        logger.LogInformation("AUDIT {Action} {Entity} {Id} {@Details}", action, entityName, entityId, details);
        return Task.CompletedTask;
    }
}

// TẠM: chưa có module điện nước nên coi như CÒN NỢ (an toàn hơn là bỏ qua BR-06).
// Khi ghép code của TV3 thì thay bằng bản dùng StudentHasOutstandingBalanceAsync.
public sealed class PendingUnpaidBillChecker : IUnpaidBillChecker
{
    public Task<bool> HasUnpaidBillsAsync(Guid studentId, CancellationToken ct) => Task.FromResult(true);
}

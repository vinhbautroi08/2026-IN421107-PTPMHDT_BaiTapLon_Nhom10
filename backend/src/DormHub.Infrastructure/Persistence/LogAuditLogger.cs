using DormHub.Application.Shared;
using Microsoft.Extensions.Logging;

namespace DormHub.Infrastructure.Persistence;

/// <summary>Temporary: writes audit entries to the log until there is an audit table.</summary>
public class LogAuditLogger(ILogger<LogAuditLogger> logger) : IAuditLogger
{
    public Task LogAsync(string action, string entityName, string entityId, object? details = null, CancellationToken ct = default)
    {
        logger.LogInformation("AUDIT {Action} {Entity} {Id} {@Details}", action, entityName, entityId, details);
        return Task.CompletedTask;
    }
}

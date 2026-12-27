using DormHub.Application.Billing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DormHub.Infrastructure.Jobs;

/// <summary>
/// Optional: every few hours marks past-due bills as Overdue and adds the late penalty.
/// The status is also refreshed lazily whenever a bill is read, so this job only keeps the stored data up to date.
/// Note: UtilityBillingService needs ICurrentUser; ask TV1 to make it return a "system" user when there is no HttpContext.
/// </summary>
public sealed class OverdueBillsHostedService(IServiceScopeFactory scopeFactory, ILogger<OverdueBillsHostedService> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(6));
        do
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var service = scope.ServiceProvider.GetRequiredService<UtilityBillingService>();
                var changed = await service.RefreshOverdueAsync(stoppingToken);
                logger.LogInformation("Overdue refresh finished: {Count} bill(s) updated.", changed);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Overdue refresh failed.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}

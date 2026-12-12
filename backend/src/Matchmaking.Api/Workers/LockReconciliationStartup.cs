using Matchmaking.Application.Matches;

namespace Matchmaking.Api.Workers;

public class LockReconciliationStartup(
    IServiceScopeFactory scopeFactory,
    ILogger<LockReconciliationStartup> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            var reconciler = scope.ServiceProvider.GetRequiredService<LockReconciler>();

            var released = await reconciler.ReconcileAsync(cancellationToken);
            if (released > 0)
                logger.LogWarning("Released {Count} stale match lock(s) at startup", released);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Lock reconciliation failed");
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
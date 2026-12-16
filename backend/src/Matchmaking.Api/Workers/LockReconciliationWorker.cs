using Matchmaking.Application.Matches;
using Matchmaking.Application.Matching;

namespace Matchmaking.Api.Workers;

public class LockReconciliationWorker(
    IServiceScopeFactory scopeFactory,
    MatchmakingOptions options,
    ILogger<LockReconciliationWorker> logger) : BackgroundService
{
    // The first pass runs before the other workers start, so it can also drop locks of matches never saved
    public override async Task StartAsync(CancellationToken cancellationToken)
    {
        await RunAsync(releaseMissing: true, cancellationToken);
        await base.StartAsync(cancellationToken);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(options.LockReconcileIntervalMinutes));

        while (await timer.WaitForNextTickAsync(stoppingToken))
            await RunAsync(releaseMissing: false, stoppingToken);
    }

    private async Task RunAsync(bool releaseMissing, CancellationToken cancellationToken)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            var reconciler = scope.ServiceProvider.GetRequiredService<LockReconciler>();

            var released = await reconciler.ReconcileAsync(releaseMissing, cancellationToken);
            if (released > 0)
                logger.LogWarning("Released {Count} stale match lock(s)", released);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Lock reconciliation failed");
        }
    }
}
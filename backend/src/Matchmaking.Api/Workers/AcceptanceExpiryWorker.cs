using Matchmaking.Application.Matches;
using Matchmaking.Application.Matching;

namespace Matchmaking.Api.Workers;

public class AcceptanceExpiryWorker(
    IServiceScopeFactory scopeFactory,
    MatchmakingOptions options,
    ILogger<AcceptanceExpiryWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(options.ExpiryCheckIntervalSeconds));

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var service = scope.ServiceProvider.GetRequiredService<IMatchAcceptanceService>();

                var expired = await service.ExpireOverdueAsync(stoppingToken);
                if (expired > 0)
                    logger.LogInformation("Cancelled {Count} match(es) that were not accepted in time", expired);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Acceptance expiry check failed");
            }
        }
    }
}
using Matchmaking.Application.Matches;
using Matchmaking.Application.Matching;

namespace Matchmaking.Api.Workers;

public class ReportDeadlineWorker(
    IServiceScopeFactory scopeFactory,
    MatchmakingOptions options,
    ILogger<ReportDeadlineWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(options.ReportCheckIntervalSeconds));

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var service = scope.ServiceProvider.GetRequiredService<IMatchResultService>();

                var handled = await service.ExpireUnreportedAsync(stoppingToken);
                if (handled > 0)
                    logger.LogInformation("Closed {Count} match(es) that were not reported in time", handled);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Report deadline check failed");
            }
        }
    }
}
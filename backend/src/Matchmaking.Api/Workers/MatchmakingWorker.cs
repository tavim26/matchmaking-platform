using Matchmaking.Application.Matching;
using Matchmaking.Domain.Enums;

namespace Matchmaking.Api.Workers;

public class MatchmakingWorker(
    IServiceScopeFactory scopeFactory,
    MatchmakingOptions options,
    ILogger<MatchmakingWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(options.CycleIntervalSeconds));

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            foreach (var mode in Enum.GetValues<GameMode>())
            {
                try
                {
                    // The DbContext is scoped, so every cycle gets its own scope
                    using var scope = scopeFactory.CreateScope();
                    var service = scope.ServiceProvider.GetRequiredService<IMatchmakingService>();

                    var created = await service.RunCycleAsync(mode, stoppingToken);
                    if (created > 0)
                        logger.LogInformation("Created {Count} {Mode} match(es)", created, mode);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception ex)
                {
                    // One failed cycle must not stop the worker
                    logger.LogError(ex, "Matchmaking cycle failed for {Mode}", mode);
                }
            }
        }
    }
}
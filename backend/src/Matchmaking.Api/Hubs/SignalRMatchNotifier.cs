using Matchmaking.Application.Notifications;
using Microsoft.AspNetCore.SignalR;

namespace Matchmaking.Api.Hubs;

public class SignalRMatchNotifier(
    IHubContext<MatchmakingHub> hub,
    ILogger<SignalRMatchNotifier> logger) : IMatchNotifier
{
    public async Task MatchFoundAsync(Guid playerId, MatchFoundDto match)
    {
        try
        {
            await hub.Clients.User(playerId.ToString()).SendAsync(MatchmakingHub.MatchFoundEvent, match);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not notify player {PlayerId} about match {MatchId}", playerId, match.MatchId);
        }
    }
    
    public Task MatchCompletedAsync(Guid playerId, MatchCompletedDto result) =>
        SendAsync(playerId, MatchmakingHub.MatchCompletedEvent, result);

    public Task MatchDisputedAsync(Guid playerId, Guid matchId) =>
        SendAsync(playerId, MatchmakingHub.MatchDisputedEvent, new { matchId });
    
    public Task MatchStartedAsync(Guid playerId, Guid matchId) =>
        SendAsync(playerId, MatchmakingHub.MatchStartedEvent, new { matchId });

    public Task MatchCancelledAsync(Guid playerId, MatchCancelledDto match) =>
        SendAsync(playerId, MatchmakingHub.MatchCancelledEvent, match);
    
    private async Task SendAsync(Guid playerId, string eventName, object payload)
    {
        try
        {
            await hub.Clients.User(playerId.ToString()).SendAsync(eventName, payload);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not send {Event} to player {PlayerId}", eventName, playerId);
        }
    }
}
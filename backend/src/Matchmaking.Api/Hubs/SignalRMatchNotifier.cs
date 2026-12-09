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
}
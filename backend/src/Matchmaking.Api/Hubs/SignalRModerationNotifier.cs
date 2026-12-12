using Matchmaking.Application.Moderation;
using Matchmaking.Application.Notifications;
using Microsoft.AspNetCore.SignalR;

namespace Matchmaking.Api.Hubs;

public class SignalRModerationNotifier(
    IHubContext<MatchmakingHub> hub,
    ILogger<SignalRModerationNotifier> logger) : IModerationNotifier
{
    public async Task SanctionReceivedAsync(Guid playerId, SanctionDto sanction)
    {
        try
        {
            await hub.Clients.User(playerId.ToString())
                .SendAsync(MatchmakingHub.SanctionReceivedEvent, sanction);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not notify player {PlayerId} about a sanction", playerId);
        }
    }
}
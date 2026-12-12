using Matchmaking.Application.Matches;
using Matchmaking.Application.Notifications;
using Matchmaking.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Matchmaking.Api.Hubs;

[Authorize]
public class MatchmakingHub(IMatchService matchService) : Hub
{
    public const string MatchFoundEvent = "MatchFound";
    
    public const string MatchStartedEvent = "MatchStarted";
    
    public const string MatchCancelledEvent = "MatchCancelled";
    
    public const string MatchCompletedEvent = "MatchCompleted";
    
    public const string MatchDisputedEvent = "MatchDisputed";
    
    public const string SanctionReceivedEvent = "SanctionReceived";

    public override async Task OnConnectedAsync()
    {
        // A reconnecting player gets the pending match again
        if (Guid.TryParse(Context.UserIdentifier, out var playerId))
        {
            var match = await matchService.GetCurrentMatchAsync(playerId, Context.ConnectionAborted);
            if (match is { Status: MatchStatus.PendingAcceptance, AcceptDeadline: not null })
            {
                await Clients.Caller.SendAsync(
                    MatchFoundEvent,
                    new MatchFoundDto(match.MatchId, match.Mode, match.AcceptDeadline.Value, match.YourTeam));
            }
        }

        await base.OnConnectedAsync();
    }
    
    
}
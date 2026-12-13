namespace Matchmaking.Application.Notifications;

public interface IMatchNotifier
{
    Task MatchFoundAsync(Guid playerId, MatchFoundDto match);
    Task MatchStartedAsync(Guid playerId, Guid matchId);
    Task MatchCancelledAsync(Guid playerId, MatchCancelledDto match);
    Task MatchCompletedAsync(Guid playerId, MatchCompletedDto result);
    Task MatchDisputedAsync(Guid playerId, Guid matchId);
}
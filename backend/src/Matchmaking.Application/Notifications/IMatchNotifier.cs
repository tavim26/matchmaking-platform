using Matchmaking.Domain.Enums;

namespace Matchmaking.Application.Notifications;

public record MatchFoundDto(Guid MatchId, GameMode Mode, DateTime AcceptDeadline, Team YourTeam);

public record MatchCancelledDto(Guid MatchId, bool Requeued, bool Penalized);

public record MatchCompletedDto(Guid MatchId, int Team1Score, int Team2Score, Team WinnerTeam, int RatingChange);
public interface IMatchNotifier
{
    Task MatchFoundAsync(Guid playerId, MatchFoundDto match);
    Task MatchStartedAsync(Guid playerId, Guid matchId);
    Task MatchCancelledAsync(Guid playerId, MatchCancelledDto match);
    Task MatchCompletedAsync(Guid playerId, MatchCompletedDto result);
    Task MatchDisputedAsync(Guid playerId, Guid matchId);
}
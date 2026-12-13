using Matchmaking.Domain.Enums;

namespace Matchmaking.Application.Matches;

public interface IMatchLifecycleService
{
    // Closes the match and applies Elo, only if the match is still in the expected status
    Task<bool> TryCompleteAsync(
        Guid matchId, MatchStatus from, int team1Score, int team2Score, CancellationToken cancellationToken);

    // Moves an in-progress match to dispute and frees its players
    Task<bool> TryDisputeAsync(Guid matchId, CancellationToken cancellationToken);

    // Cancels an in-progress match that nobody reported and frees its players
    Task<bool> TryCancelUnreportedAsync(Guid matchId, CancellationToken cancellationToken);
}
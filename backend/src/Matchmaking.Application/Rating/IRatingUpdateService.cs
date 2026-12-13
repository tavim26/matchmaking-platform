using Matchmaking.Domain.Enums;

namespace Matchmaking.Application.Rating;

public interface IRatingUpdateService
{
    // Applies Elo to every participant and returns the rating change per player.
    // It must run inside the transaction that closes the match.
    Task<IReadOnlyDictionary<Guid, int>> ApplyAsync(
        Guid matchId, Team winner, CancellationToken cancellationToken);
}
namespace Matchmaking.Application.Matches;

public interface IMatchService
{
    // Returns null when the player has no pending or running match
    Task<CurrentMatchDto?> GetCurrentMatchAsync(Guid playerId, CancellationToken cancellationToken);
}
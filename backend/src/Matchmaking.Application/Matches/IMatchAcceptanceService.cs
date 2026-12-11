namespace Matchmaking.Application.Matches;

public enum RespondResult
{
    Accepted,
    MatchStarted,
    Declined,
    NotFound,
    NotPending
}

public interface IMatchAcceptanceService
{
    Task<RespondResult> AcceptAsync(Guid matchId, Guid playerId, CancellationToken cancellationToken);
    Task<RespondResult> DeclineAsync(Guid matchId, Guid playerId, CancellationToken cancellationToken);

    // Cancels matches whose accept deadline passed; returns how many were cancelled
    Task<int> ExpireOverdueAsync(CancellationToken cancellationToken);
}
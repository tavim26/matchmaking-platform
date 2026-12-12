namespace Matchmaking.Application.Matches;

public interface IMatchResultService
{
    Task<ReportResult> ReportScoreAsync(
        Guid matchId, Guid playerId, ScoreRequest score, CancellationToken cancellationToken);

    Task<IReadOnlyList<DisputeDto>> GetDisputesAsync(CancellationToken cancellationToken);

    Task<ResolveResult> ResolveDisputeAsync(
        Guid matchId, ScoreRequest score, CancellationToken cancellationToken);
    
    Task<int> ExpireUnreportedAsync(CancellationToken cancellationToken);
}
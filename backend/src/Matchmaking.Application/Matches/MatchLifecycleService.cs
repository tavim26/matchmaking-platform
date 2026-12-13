using Matchmaking.Application.Abstractions;
using Matchmaking.Application.Notifications;
using Matchmaking.Application.Queue;
using Matchmaking.Application.Rating;
using Matchmaking.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Matchmaking.Application.Matches;

public class MatchLifecycleService(
    IAppDbContext db,
    IMatchmakingQueue queue,
    IMatchNotifier notifier,
    IRatingUpdateService ratings) : IMatchLifecycleService
{
    // Closes the match only if it is still in the expected status, so it happens exactly once
    public async Task<bool> TryCompleteAsync(
        Guid matchId, MatchStatus from, int team1Score, int team2Score, CancellationToken cancellationToken)
    {
        var winner = team1Score > team2Score ? Team.Team1 : Team.Team2;
        var now = DateTime.UtcNow;

        // The status change and the rating updates are committed together or not at all
        await using var transaction = await db.BeginTransactionAsync(cancellationToken);

        var updated = await db.Matches
            .Where(m => m.Id == matchId && m.Status == from)
            .ExecuteUpdateAsync(s => s
                .SetProperty(m => m.Status, MatchStatus.Completed)
                .SetProperty(m => m.Team1Score, (int?)team1Score)
                .SetProperty(m => m.Team2Score, (int?)team2Score)
                .SetProperty(m => m.WinnerTeam, (Team?)winner)
                .SetProperty(m => m.CompletedAt, (DateTime?)now), cancellationToken);

        if (updated == 0)
            return false;

        var ratingChanges = await ratings.ApplyAsync(matchId, winner, cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        // A disputed match already freed its players when the dispute opened
        if (from == MatchStatus.InProgress)
            await queue.ReleaseMatchLocksAsync(ratingChanges.Keys.ToList(), matchId);

        foreach (var (playerId, change) in ratingChanges)
        {
            await notifier.MatchCompletedAsync(
                playerId, new MatchCompletedDto(matchId, team1Score, team2Score, winner, change));
        }

        return true;
    }

    // The status condition lets only one caller handle the dispute
    public async Task<bool> TryDisputeAsync(Guid matchId, CancellationToken cancellationToken)
    {
        var disputed = await db.Matches
            .Where(m => m.Id == matchId && m.Status == MatchStatus.InProgress)
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.Status, MatchStatus.Disputed), cancellationToken);

        if (disputed == 0)
            return false;

        var playerIds = await GetParticipantIdsAsync(matchId, cancellationToken);
        await queue.ReleaseMatchLocksAsync(playerIds, matchId);

        foreach (var id in playerIds)
            await notifier.MatchDisputedAsync(id, matchId);

        return true;
    }

    // A report that arrives meanwhile keeps the match alive until the next check turns it into a dispute
    public async Task<bool> TryCancelUnreportedAsync(Guid matchId, CancellationToken cancellationToken)
    {
        var cancelled = await db.Matches
            .Where(m => m.Id == matchId && m.Status == MatchStatus.InProgress && !m.Reports.Any())
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.Status, MatchStatus.Cancelled), cancellationToken);

        if (cancelled == 0)
            return false;

        var playerIds = await GetParticipantIdsAsync(matchId, cancellationToken);
        await queue.ReleaseMatchLocksAsync(playerIds, matchId);

        foreach (var id in playerIds)
            await notifier.MatchCancelledAsync(id, new MatchCancelledDto(matchId, false, false));

        return true;
    }

    private Task<List<Guid>> GetParticipantIdsAsync(Guid matchId, CancellationToken cancellationToken) =>
        db.MatchParticipants
            .AsNoTracking()
            .Where(p => p.MatchId == matchId)
            .Select(p => p.PlayerId)
            .ToListAsync(cancellationToken);
}
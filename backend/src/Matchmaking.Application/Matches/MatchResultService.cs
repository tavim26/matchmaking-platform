using Matchmaking.Application.Abstractions;
using Matchmaking.Application.Notifications;
using Matchmaking.Application.Queue;
using Matchmaking.Domain.Entities;
using Matchmaking.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Matchmaking.Application.Matches;

public class MatchResultService(
    IAppDbContext db,
    IMatchmakingQueue queue,
    IMatchNotifier notifier) : IMatchResultService
{
    public async Task<ReportResult> ReportScoreAsync(
        Guid matchId, Guid playerId, ScoreRequest score, CancellationToken cancellationToken)
    {
        var match = await db.Matches
            .AsNoTracking()
            .Where(m => m.Id == matchId)
            .Select(m => new
            {
                m.Status,
                Participants = m.Participants
                    .Select(p => new { p.PlayerId, p.Team, p.RatingAtStart })
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        var me = match?.Participants.FirstOrDefault(p => p.PlayerId == playerId);
        if (match is null || me is null)
            return ReportResult.NotFound;

        if (match.Status != MatchStatus.InProgress)
            return ReportResult.NotReportable;

        // The reporter of a team is its highest rated player (ties broken by id)
        var reporter = match.Participants
            .Where(p => p.Team == me.Team)
            .OrderByDescending(p => p.RatingAtStart)
            .ThenBy(p => p.PlayerId)
            .First();
        if (reporter.PlayerId != playerId)
            return ReportResult.NotCaptain;

        if (await db.MatchReports.AnyAsync(r => r.MatchId == matchId && r.Team == me.Team, cancellationToken))
            return ReportResult.AlreadyReported;

        db.MatchReports.Add(new MatchReport
        {
            MatchId = matchId,
            Team = me.Team,
            ReportedByPlayerId = playerId,
            Team1Score = score.Team1Score,
            Team2Score = score.Team2Score
        });

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // The primary key (match, team) rejected a concurrent duplicate report
            return ReportResult.AlreadyReported;
        }

        var reports = await db.MatchReports
            .AsNoTracking()
            .Where(r => r.MatchId == matchId)
            .ToListAsync(cancellationToken);

        if (reports.Count < 2)
            return ReportResult.Recorded;

        if (reports[0].Team1Score == reports[1].Team1Score && reports[0].Team2Score == reports[1].Team2Score)
        {
            var completed = await TryCompleteAsync(
                matchId, MatchStatus.InProgress, reports[0].Team1Score, reports[0].Team2Score, cancellationToken);
            return completed ? ReportResult.Completed : ReportResult.Recorded;
        }

        var disputed = await db.Matches
            .Where(m => m.Id == matchId && m.Status == MatchStatus.InProgress)
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.Status, MatchStatus.Disputed), cancellationToken);
        if (disputed == 0)
            return ReportResult.Recorded;

        // The match is over for the players; only its result is waiting for a moderator
        var playerIds = await GetParticipantIdsAsync(matchId, cancellationToken);
        await queue.ReleaseMatchLocksAsync(playerIds, matchId);
        foreach (var id in playerIds)
            await notifier.MatchDisputedAsync(id, matchId);

        return ReportResult.Disputed;
    }

    public async Task<IReadOnlyList<DisputeDto>> GetDisputesAsync(CancellationToken cancellationToken) =>
        await db.Matches
            .AsNoTracking()
            .Where(m => m.Status == MatchStatus.Disputed)
            .OrderBy(m => m.CreatedAt)
            .Select(m => new DisputeDto(
                m.Id,
                m.Mode,
                m.CreatedAt,
                m.Reports
                    .Select(r => new ScoreReportDto(
                        r.Team, r.ReportedBy.Username, r.Team1Score, r.Team2Score, r.CreatedAt))
                    .ToList(),
                m.Participants.Where(p => p.Team == Team.Team1).Select(p => p.Player.Username).ToList(),
                m.Participants.Where(p => p.Team == Team.Team2).Select(p => p.Player.Username).ToList()))
            .ToListAsync(cancellationToken);

    public async Task<ResolveResult> ResolveDisputeAsync(
        Guid matchId, ScoreRequest score, CancellationToken cancellationToken)
    {
        if (!await db.Matches.AnyAsync(m => m.Id == matchId, cancellationToken))
            return ResolveResult.NotFound;

        var resolved = await TryCompleteAsync(
            matchId, MatchStatus.Disputed, score.Team1Score, score.Team2Score, cancellationToken);
        return resolved ? ResolveResult.Resolved : ResolveResult.NotDisputed;
    }

    // Closes the match only if it is still in the expected status, so it happens exactly once
    private async Task<bool> TryCompleteAsync(
        Guid matchId, MatchStatus from, int team1Score, int team2Score, CancellationToken cancellationToken)
    {
        var winner = team1Score > team2Score ? Team.Team1 : Team.Team2;
        var now = DateTime.UtcNow;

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

        var playerIds = await GetParticipantIdsAsync(matchId, cancellationToken);

        // A disputed match already freed its players when the dispute opened
        if (from == MatchStatus.InProgress)
            await queue.ReleaseMatchLocksAsync(playerIds, matchId);

        var result = new MatchCompletedDto(matchId, team1Score, team2Score, winner);
        foreach (var id in playerIds)
            await notifier.MatchCompletedAsync(id, result);

        return true;
    }

    private Task<List<Guid>> GetParticipantIdsAsync(Guid matchId, CancellationToken cancellationToken) =>
        db.MatchParticipants
            .AsNoTracking()
            .Where(p => p.MatchId == matchId)
            .Select(p => p.PlayerId)
            .ToListAsync(cancellationToken);
}
using Matchmaking.Application.Abstractions;
using Matchmaking.Application.Matching;
using Matchmaking.Domain.Entities;
using Matchmaking.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Matchmaking.Application.Matches;

public class MatchResultService(
    IAppDbContext db,
    IMatchLifecycleService lifecycle,
    MatchmakingOptions options) : IMatchResultService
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

        var scoresAgree = reports[0].Team1Score == reports[1].Team1Score
                          && reports[0].Team2Score == reports[1].Team2Score;

        if (scoresAgree)
        {
            var completed = await lifecycle.TryCompleteAsync(
                matchId, MatchStatus.InProgress, reports[0].Team1Score, reports[0].Team2Score, cancellationToken);
            return completed ? ReportResult.Completed : ReportResult.Recorded;
        }

        return await lifecycle.TryDisputeAsync(matchId, cancellationToken)
            ? ReportResult.Disputed
            : ReportResult.Recorded;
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

        var resolved = await lifecycle.TryCompleteAsync(
            matchId, MatchStatus.Disputed, score.Team1Score, score.Team2Score, cancellationToken);
        return resolved ? ResolveResult.Resolved : ResolveResult.NotDisputed;
    }

    public async Task<int> ExpireUnreportedAsync(CancellationToken cancellationToken)
    {
        var cutoff = DateTime.UtcNow.AddMinutes(-options.ReportTimeoutMinutes);

        var overdue = await db.Matches
            .AsNoTracking()
            .Where(m => m.Status == MatchStatus.InProgress && m.AcceptDeadline < cutoff)
            .Select(m => new { m.Id, HasReports = m.Reports.Any() })
            .ToListAsync(cancellationToken);

        var handled = 0;
        foreach (var match in overdue)
        {
            var done = match.HasReports
                ? await lifecycle.TryDisputeAsync(match.Id, cancellationToken)
                : await lifecycle.TryCancelUnreportedAsync(match.Id, cancellationToken);

            if (done)
                handled++;
        }

        return handled;
    }
}
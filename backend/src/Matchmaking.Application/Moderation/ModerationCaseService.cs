using Matchmaking.Application.Abstractions;
using Matchmaking.Application.Auth;
using Matchmaking.Application.Notifications;
using Matchmaking.Application.Queue;
using Matchmaking.Domain.Entities;
using Matchmaking.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Matchmaking.Application.Moderation;

public class ModerationCaseService(
    IAppDbContext db,
    IMatchmakingQueue queue,
    IModerationNotifier notifier,
    IIdentityService identityService) : IModerationCaseService
{
    public async Task<IReadOnlyList<CaseSummaryDto>> GetCasesAsync(
        CaseStatus status, CancellationToken cancellationToken) =>
        await db.ModerationCases
            .AsNoTracking()
            .Where(c => c.Status == status)
            .OrderBy(c => c.CreatedAt)
            .Select(c => new CaseSummaryDto(
                c.Id,
                c.Player.Username,
                c.CreatedAt,
                db.PlayerReports.Count(r => r.ReportedPlayerId == c.PlayerId && r.CreatedAt >= c.ReportsFrom),
                db.PlayerReports
                    .Where(r => r.ReportedPlayerId == c.PlayerId && r.CreatedAt >= c.ReportsFrom)
                    .Select(r => r.ReporterId)
                    .Distinct()
                    .Count()))
            .ToListAsync(cancellationToken);

    public async Task<CaseDetailsDto?> GetCaseAsync(Guid caseId, CancellationToken cancellationToken)
    {
        var moderationCase = await db.ModerationCases
            .AsNoTracking()
            .Where(c => c.Id == caseId)
            .Select(c => new
            {
                c.Id,
                c.Status,
                c.CreatedAt,
                c.PlayerId,
                c.ReportsFrom,
                c.Player.Username,
                c.Player.Rating,
                c.Player.IsBanned,
                c.Player.SuspendedUntil
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (moderationCase is null)
            return null;

        var reports = await db.PlayerReports
            .AsNoTracking()
            .Where(r => r.ReportedPlayerId == moderationCase.PlayerId && r.CreatedAt >= moderationCase.ReportsFrom)
            .OrderBy(r => r.CreatedAt)
            .Select(r => new CaseReportDto(r.Reporter.Username, r.Category, r.Description, r.MatchId, r.CreatedAt))
            .ToListAsync(cancellationToken);

        var matchIds = reports.Select(r => r.MatchId).Distinct().ToList();
        var matches = await db.Matches
            .AsNoTracking()
            .Where(m => matchIds.Contains(m.Id))
            .OrderBy(m => m.CreatedAt)
            .Select(m => new CaseMatchDto(m.Id, m.Mode, m.Status, m.Team1Score, m.Team2Score, m.CompletedAt))
            .ToListAsync(cancellationToken);

        var sanctions = await db.Sanctions
            .AsNoTracking()
            .Where(s => s.PlayerId == moderationCase.PlayerId)
            .OrderByDescending(s => s.CreatedAt)
            .Select(s => new SanctionDto(s.Type, s.Reason, s.CreatedAt, s.ExpiresAt))
            .ToListAsync(cancellationToken);

        var completed = db.MatchParticipants
            .AsNoTracking()
            .Where(mp => mp.PlayerId == moderationCase.PlayerId && mp.Match.Status == MatchStatus.Completed);
        var played = await completed.CountAsync(cancellationToken);
        var wins = await completed.CountAsync(mp => mp.Team == mp.Match.WinnerTeam, cancellationToken);

        var player = new CasePlayerDto(
            moderationCase.Username, moderationCase.Rating, played, wins,
            moderationCase.IsBanned, moderationCase.SuspendedUntil);

        return new CaseDetailsDto(
            moderationCase.Id, moderationCase.Status, moderationCase.CreatedAt,
            player, reports, matches, sanctions, SanctionLadder.Suggest(sanctions.Count));
    }

    public async Task<(ResolveCaseResult Result, SanctionDto? Sanction)> ResolveAsync(Guid caseId, Guid moderatorId, ResolveCaseRequest request, CancellationToken cancellationToken)
    {
        var playerId = await db.ModerationCases
            .AsNoTracking()
            .Where(c => c.Id == caseId)
            .Select(c => (Guid?)c.PlayerId)
            .FirstOrDefaultAsync(cancellationToken);

        if (playerId is null)
            return (ResolveCaseResult.NotFound, null);
        
        // Moderators and admins cannot be sanctioned through a case; the case can still be dismissed
        if (request.Sanction is not null && await identityService.IsStaffAsync(playerId.Value))
            return (ResolveCaseResult.ProtectedPlayer, null);

        var now = DateTime.UtcNow;
        var sanctionType = request.Sanction;
        DateTime? expiresAt = sanctionType == SanctionType.Suspension
            ? now.AddHours(request.SuspensionHours!.Value)
            : null;

        // Closing the case and punishing the player are committed together or not at all
        await using var transaction = await db.BeginTransactionAsync(cancellationToken);

        // Only one moderator can close a case, even if two resolve it at the same moment
        var closed = await db.ModerationCases
            .Where(c => c.Id == caseId && c.Status == CaseStatus.Open)
            .ExecuteUpdateAsync(s => s
                .SetProperty(c => c.Status, CaseStatus.Resolved)
                .SetProperty(c => c.ResolvedAt, (DateTime?)now)
                .SetProperty(c => c.ResolvedById, (Guid?)moderatorId), cancellationToken);

        if (closed == 0)
            return (ResolveCaseResult.AlreadyResolved, null);

        SanctionDto? issued = null;

        if (sanctionType is not null)
        {
            var reason = request.Note.Trim();

            db.Sanctions.Add(new Sanction
            {
                PlayerId = playerId.Value,
                Type = sanctionType.Value,
                Reason = reason,
                IssuedById = moderatorId,
                CaseId = caseId,
                CreatedAt = now,
                ExpiresAt = expiresAt
            });
            await db.SaveChangesAsync(cancellationToken);

            if (sanctionType == SanctionType.Suspension)
            {
                await db.Players
                    .Where(p => p.Id == playerId)
                    .ExecuteUpdateAsync(s => s.SetProperty(p => p.SuspendedUntil, expiresAt), cancellationToken);
            }
            else if (sanctionType == SanctionType.Ban)
            {
                await db.Players
                    .Where(p => p.Id == playerId)
                    .ExecuteUpdateAsync(s => s.SetProperty(p => p.IsBanned, true), cancellationToken);
            }

            issued = new SanctionDto(sanctionType.Value, reason, now, expiresAt);
        }

        await transaction.CommitAsync(cancellationToken);

        if (issued is not null)
        {
            // A suspended or banned player must not stay in the queue
            if (sanctionType != SanctionType.Warning)
                await queue.LeaveAsync(playerId.Value);

            await notifier.SanctionReceivedAsync(playerId.Value, issued);
        }

        return (ResolveCaseResult.Resolved, issued);
    }
}
using Matchmaking.Application.Abstractions;
using Matchmaking.Domain.Entities;
using Matchmaking.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Matchmaking.Application.Moderation;

public class ReportService(IAppDbContext db, ModerationOptions options) : IReportService
{
    private static readonly TimeSpan DailyWindow = TimeSpan.FromHours(24);

    public async Task<CreateReportResult> CreateAsync(
        Guid reporterId, CreatePlayerReportRequest request, CancellationToken cancellationToken)
    {
        var reportedId = await db.Players
            .AsNoTracking()
            .Where(p => p.Username == request.ReportedUsername)
            .Select(p => (Guid?)p.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (reportedId is null)
            return CreateReportResult.PlayerNotFound;

        if (reportedId == reporterId)
            return CreateReportResult.SelfReport;

        var match = await db.Matches
            .AsNoTracking()
            .Where(m => m.Id == request.MatchId)
            .Select(m => new
            {
                m.Status,
                m.CreatedAt,
                m.CompletedAt,
                Players = m.Participants.Select(p => p.PlayerId).ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (match is null)
            return CreateReportResult.MatchNotFound;

        if (!match.Players.Contains(reporterId) || !match.Players.Contains(reportedId.Value))
            return CreateReportResult.NotParticipants;

        // Only a match that was actually played, and recently, can be reported
        var now = DateTime.UtcNow;
        var wasPlayed = match.Status is MatchStatus.InProgress or MatchStatus.Completed or MatchStatus.Disputed;
        var lastActivity = match.CompletedAt ?? match.CreatedAt;
        if (!wasPlayed || now - lastActivity > TimeSpan.FromHours(options.ReportWindowHours))
            return CreateReportResult.MatchNotReportable;

        var alreadyReported = await db.PlayerReports.AnyAsync(
            r => r.ReporterId == reporterId
                 && r.ReportedPlayerId == reportedId
                 && r.MatchId == request.MatchId,
            cancellationToken);
        if (alreadyReported)
            return CreateReportResult.AlreadyReported;

        var since = now - DailyWindow;
        var usedToday = await db.PlayerReports.CountAsync(
            r => r.ReporterId == reporterId && r.CreatedAt > since, cancellationToken);
        if (usedToday >= options.DailyReportLimit)
            return CreateReportResult.DailyLimitReached;

        db.PlayerReports.Add(new PlayerReport
        {
            ReporterId = reporterId,
            ReportedPlayerId = reportedId.Value,
            MatchId = request.MatchId,
            Category = request.Category,
            Description = request.Description.Trim()
        });

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // The unique index rejected a concurrent duplicate
            return CreateReportResult.AlreadyReported;
        }

        return CreateReportResult.Created;
    }

    public async Task<MyReportsDto> GetMineAsync(Guid reporterId, CancellationToken cancellationToken)
    {
        var since = DateTime.UtcNow - DailyWindow;

        var usedToday = await db.PlayerReports.CountAsync(
            r => r.ReporterId == reporterId && r.CreatedAt > since, cancellationToken);

        var items = await db.PlayerReports
            .AsNoTracking()
            .Where(r => r.ReporterId == reporterId)
            .OrderByDescending(r => r.CreatedAt)
            .Take(20)
            .Select(r => new MyReportDto(
                r.Id, r.MatchId, r.ReportedPlayer.Username, r.Category, r.Description, r.CreatedAt))
            .ToListAsync(cancellationToken);

        return new MyReportsDto(usedToday, options.DailyReportLimit, items);
    }
}
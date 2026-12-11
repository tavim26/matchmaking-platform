using Matchmaking.Application.Abstractions;
using Matchmaking.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Matchmaking.Application.Players;

public class PlayerService(IAppDbContext db) : IPlayerService
{
    public async Task<PlayerProfileDto?> GetProfileAsync(string username, CancellationToken cancellationToken)
    {
        var player = await db.Players
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Username == username, cancellationToken);

        if (player is null)
            return null;

        // Rank = number of players with a strictly higher rating, plus one
        var rank = await db.Players.CountAsync(p => p.Rating > player.Rating, cancellationToken) + 1;

        var completed = db.MatchParticipants
            .AsNoTracking()
            .Where(mp => mp.PlayerId == player.Id && mp.Match.Status == MatchStatus.Completed);

        var played = await completed.CountAsync(cancellationToken);
        var wins = await completed.CountAsync(mp => mp.Team == mp.Match.WinnerTeam, cancellationToken);
        var winRate = played == 0 ? 0 : Math.Round(wins * 100.0 / played, 1);

        return new PlayerProfileDto(
            player.Id, player.Username, player.Rating, rank, player.CreatedAt, played, wins, winRate);
    }
    
    
    public async Task<IReadOnlyList<RatingPointDto>?> GetRatingHistoryAsync(
        string username, int limit, CancellationToken cancellationToken)
    {
        limit = Math.Clamp(limit, 1, 500);

        var playerId = await db.Players
            .AsNoTracking()
            .Where(p => p.Username == username)
            .Select(p => (Guid?)p.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (playerId is null)
            return null;

        // Take the latest points, then flip them so the chart reads left to right
        var points = await db.RatingChanges
            .AsNoTracking()
            .Where(r => r.PlayerId == playerId)
            .OrderByDescending(r => r.CreatedAt)
            .Take(limit)
            .Select(r => new RatingPointDto(r.CreatedAt, r.RatingAfter, r.RatingAfter - r.RatingBefore, r.Mode))
            .ToListAsync(cancellationToken);

        points.Reverse();
        return points;
    }

    public async Task<PagedResult<LeaderboardEntryDto>> GetLeaderboardAsync(int page, int pageSize, string? search, CancellationToken cancellationToken)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = db.Players.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(p => p.Username.ToLower().Contains(term));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        

        var allPlayers = db.Players;

        // Rank is global (players with a higher rating + 1), not the position in the filtered list
        var items = await query
            .OrderByDescending(p => p.Rating)
            .ThenBy(p => p.Username)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new LeaderboardEntryDto(
                allPlayers.Count(other => other.Rating > p.Rating) + 1,
                p.Username,
                p.Rating))
            .ToListAsync(cancellationToken);

        return new PagedResult<LeaderboardEntryDto>(items, page, pageSize, totalCount);

    }
    
    public async Task<PagedResult<MatchHistoryEntryDto>?> GetMatchHistoryAsync(string username, int page, int pageSize, CancellationToken cancellationToken)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var playerId = await db.Players
            .AsNoTracking()
            .Where(p => p.Username == username)
            .Select(p => (Guid?)p.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (playerId is null)
            return null;

        var query = db.MatchParticipants
            .AsNoTracking()
            .Where(mp => mp.PlayerId == playerId && mp.Match.Status == MatchStatus.Completed);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(mp => mp.Match.CompletedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(mp => new MatchHistoryEntryDto(
                mp.MatchId,
                mp.Match.Mode,
                mp.Match.CompletedAt ?? mp.Match.CreatedAt,
                mp.Team == mp.Match.WinnerTeam,
                mp.Team == Team.Team1 ? mp.Match.Team1Score ?? 0 : mp.Match.Team2Score ?? 0,
                mp.Team == Team.Team1 ? mp.Match.Team2Score ?? 0 : mp.Match.Team1Score ?? 0,
                db.RatingChanges
                    .Where(r => r.MatchId == mp.MatchId && r.PlayerId == mp.PlayerId)
                    .Select(r => (int?)(r.RatingAfter - r.RatingBefore))
                    .FirstOrDefault()))
            .ToListAsync(cancellationToken);

        return new PagedResult<MatchHistoryEntryDto>(items, page, pageSize, totalCount);
    }
}
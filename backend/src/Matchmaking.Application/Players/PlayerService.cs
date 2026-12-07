using Matchmaking.Application.Abstractions;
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

        return new PlayerProfileDto(player.Id, player.Username, player.Rating, rank, player.CreatedAt);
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

        var players = await query
            .OrderByDescending(p => p.Rating)
            .ThenBy(p => p.Username)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new { p.Username, p.Rating })
            .ToListAsync(cancellationToken);

        var offset = (page - 1) * pageSize;
        var items = players
            .Select((p, index) => new LeaderboardEntryDto(offset + index + 1, p.Username, p.Rating))
            .ToList();

        return new PagedResult<LeaderboardEntryDto>(items, page, pageSize, totalCount);
    }
}
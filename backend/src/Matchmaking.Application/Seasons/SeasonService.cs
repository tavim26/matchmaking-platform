using Matchmaking.Application.Abstractions;
using Matchmaking.Application.Players;
using Matchmaking.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Matchmaking.Application.Seasons;

public class SeasonService(IAppDbContext db) : ISeasonService
{
    // Every player starts a season from the same base rating
    private const int SeasonStartRating = 1000;

    public async Task<(CreateSeasonResult Result, SeasonDto? Season)> CreateAsync(CreateSeasonRequest request, CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        var startsAt = AsUtc(request.StartsAt);
        var endsAt = AsUtc(request.EndsAt);

        if (await db.Seasons.AnyAsync(s => s.Name == name, cancellationToken))
            return (CreateSeasonResult.NameTaken, null);

        // Two seasons must never cover the same moment
        if (await db.Seasons.AnyAsync(s => s.StartsAt < endsAt && s.EndsAt > startsAt, cancellationToken))
            return (CreateSeasonResult.Overlaps, null);

        var season = new Season { Name = name, StartsAt = startsAt, EndsAt = endsAt };
        db.Seasons.Add(season);
        await db.SaveChangesAsync(cancellationToken);

        return (CreateSeasonResult.Created, ToDto(season, DateTime.UtcNow));
    }

    public async Task<IReadOnlyList<SeasonDto>> ListAsync(CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var seasons = await db.Seasons
            .AsNoTracking()
            .OrderByDescending(s => s.StartsAt)
            .ToListAsync(cancellationToken);

        return seasons.Select(s => ToDto(s, now)).ToList();
    }

    public async Task<PagedResult<SeasonLeaderboardEntryDto>?> GetLeaderboardAsync(Guid seasonId, int page, int pageSize, string? search, CancellationToken cancellationToken)
    {
        var season = await db.Seasons
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == seasonId, cancellationToken);

        if (season is null)
            return null;

        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        // A season is the sum of the rating changes made while it was running
        var totals = await db.RatingChanges
            .AsNoTracking()
            .Where(c => c.CreatedAt >= season.StartsAt && c.CreatedAt < season.EndsAt)
            .GroupBy(c => c.PlayerId)
            .Select(g => new
            {
                PlayerId = g.Key,
                Delta = g.Sum(c => c.RatingAfter - c.RatingBefore),
                Matches = g.Count()
            })
            .ToListAsync(cancellationToken);

        var ids = totals.Select(t => t.PlayerId).ToList();
        var usernames = await db.Players
            .AsNoTracking()
            .Where(p => ids.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, p => p.Username, cancellationToken);

        var standings = totals.Select(t => new SeasonStanding(
            usernames[t.PlayerId], SeasonStartRating + t.Delta, t.Matches));

        // Ranks are computed on the whole season, so searching does not change them
        IEnumerable<SeasonLeaderboardEntryDto> entries = SeasonRanking.Rank(standings);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            entries = entries.Where(e => e.Username.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        var all = entries.ToList();
        var items = all.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        return new PagedResult<SeasonLeaderboardEntryDto>(items, page, pageSize, all.Count);
    }

    
    private static DateTime AsUtc(DateTime value) =>
        value.Kind == DateTimeKind.Unspecified
            ? DateTime.SpecifyKind(value, DateTimeKind.Utc)
            : value.ToUniversalTime();

    private static SeasonDto ToDto(Season season, DateTime now) =>
        new(season.Id, season.Name, season.StartsAt, season.EndsAt,
            season.StartsAt <= now && now < season.EndsAt);
}
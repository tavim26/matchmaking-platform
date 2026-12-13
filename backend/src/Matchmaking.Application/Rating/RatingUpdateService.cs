using Matchmaking.Application.Abstractions;
using Matchmaking.Domain.Entities;
using Matchmaking.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Matchmaking.Application.Rating;

public class RatingUpdateService(IAppDbContext db) : IRatingUpdateService
{
    public async Task<IReadOnlyDictionary<Guid, int>> ApplyAsync(
        Guid matchId, Team winner, CancellationToken cancellationToken)
    {
        var match = await db.Matches
            .AsNoTracking()
            .Where(m => m.Id == matchId)
            .Select(m => new
            {
                m.Mode,
                Participants = m.Participants
                    .Select(p => new { p.PlayerId, p.Team, p.RatingAtStart })
                    .ToList()
            })
            .FirstAsync(cancellationToken);

        var team1 = match.Participants.Where(p => p.Team == Team.Team1).ToList();
        var team2 = match.Participants.Where(p => p.Team == Team.Team2).ToList();

        var elo = EloCalculator.Calculate(
            team1.Average(p => p.RatingAtStart),
            team2.Average(p => p.RatingAtStart),
            winner);

        var changes = new Dictionary<Guid, int>();
        foreach (var p in team1)
            changes[p.PlayerId] = elo.Team1Delta;
        foreach (var p in team2)
            changes[p.PlayerId] = elo.Team2Delta;

        // Relative update, so a concurrent change to a player's rating is never overwritten
        foreach (var group in changes.GroupBy(c => c.Value))
        {
            var ids = group.Select(c => c.Key).ToList();
            var delta = group.Key;

            await db.Players
                .Where(p => ids.Contains(p.Id))
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.Rating, p => p.Rating + delta), cancellationToken);
        }

        var allIds = changes.Keys.ToList();
        var ratingsAfter = await db.Players
            .AsNoTracking()
            .Where(p => allIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, p => p.Rating, cancellationToken);

        db.RatingChanges.AddRange(changes.Select(c => new RatingChange
        {
            PlayerId = c.Key,
            MatchId = matchId,
            Mode = match.Mode,
            RatingBefore = ratingsAfter[c.Key] - c.Value,
            RatingAfter = ratingsAfter[c.Key]
        }));
        await db.SaveChangesAsync(cancellationToken);

        return changes;
    }
}
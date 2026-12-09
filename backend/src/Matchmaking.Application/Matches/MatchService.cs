using Matchmaking.Application.Abstractions;
using Matchmaking.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Matchmaking.Application.Matches;

public class MatchService(IAppDbContext db) : IMatchService
{
    public async Task<CurrentMatchDto?> GetCurrentMatchAsync(Guid playerId, CancellationToken cancellationToken)
    {
        var match = await db.Matches
            .AsNoTracking()
            .Where(m => (m.Status == MatchStatus.PendingAcceptance || m.Status == MatchStatus.InProgress)
                        && m.Participants.Any(p => p.PlayerId == playerId))
            .Select(m => new
            {
                m.Id,
                m.Mode,
                m.Status,
                m.AcceptDeadline,
                Participants = m.Participants
                    .Select(p => new { p.PlayerId, p.Team, p.Accepted, p.RatingAtStart, p.Player.Username })
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (match is null)
            return null;

        var yourTeam = match.Participants.First(p => p.PlayerId == playerId).Team;

        MatchPlayerDto[] PlayersOf(Team team) => match.Participants
            .Where(p => p.Team == team)
            .OrderByDescending(p => p.RatingAtStart)
            .Select(p => new MatchPlayerDto(p.Username, p.RatingAtStart, p.Accepted))
            .ToArray();

        return new CurrentMatchDto(
            match.Id, match.Mode, match.Status, match.AcceptDeadline,
            yourTeam, PlayersOf(Team.Team1), PlayersOf(Team.Team2));
    }
}
using Matchmaking.Application.Abstractions;
using Matchmaking.Application.Notifications;
using Matchmaking.Application.Queue;
using Matchmaking.Domain.Entities;
using Matchmaking.Domain.Enums;

namespace Matchmaking.Application.Matching;

public class MatchmakingService(
    IMatchmakingQueue queue,
    IAppDbContext db,
    MatchFinder finder,
    MatchmakingOptions options,
    IMatchNotifier notifier) : IMatchmakingService
{
    public async Task<int> RunCycleAsync(GameMode mode, CancellationToken cancellationToken)
    {
        var queued = await queue.GetQueuedPlayersAsync(mode);
        if (queued.Count < mode.PlayersPerMatch())
            return 0;

        var created = 0;

        foreach (var proposal in finder.FindMatches(queued, mode, DateTime.UtcNow))
        {
            var players = proposal.Team1.Concat(proposal.Team2).ToList();
            var match = BuildMatch(mode, proposal);

            // Claim the players atomically; skip if any of them left the queue meanwhile
            var locked = await queue.TryLockForMatchAsync(
                players.Select(p => p.PlayerId).ToList(), mode, match.Id);
            if (!locked)
                continue;

            try
            {
                db.Matches.Add(match);
                await db.SaveChangesAsync(cancellationToken);
            }
            catch
            {
                // Players are already out of the queue: give them back their place
                await queue.RequeueAsync(players, mode);
                throw;
            }
            
            created++;
            
            // The match is saved; a failed notification must not undo it
            foreach (var participant in match.Participants)
            {
                await notifier.MatchFoundAsync(
                    participant.PlayerId,
                    new MatchFoundDto(match.Id, mode, match.AcceptDeadline!.Value, participant.Team));
            }
        }

        return created;
    }

    private Match BuildMatch(GameMode mode, MatchProposal proposal)
    {
        var match = new Match
        {
            Mode = mode,
            AcceptDeadline = DateTime.UtcNow.AddSeconds(options.AcceptTimeoutSeconds)
        };

        match.Participants.AddRange(proposal.Team1.Select(p => ToParticipant(match, p, Team.Team1)));
        match.Participants.AddRange(proposal.Team2.Select(p => ToParticipant(match, p, Team.Team2)));
        return match;
    }

    private static MatchParticipant ToParticipant(Match match, QueuedPlayer player, Team team) => new()
    {
        MatchId = match.Id,
        PlayerId = player.PlayerId,
        Team = team,
        RatingAtStart = player.Rating,
        QueueJoinedAt = player.JoinedAtUtc
    };
}
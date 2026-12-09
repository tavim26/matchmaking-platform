using System.Numerics;
using Matchmaking.Domain.Enums;

namespace Matchmaking.Application.Matching;

public class MatchFinder(MatchmakingOptions options)
{
    public IReadOnlyList<MatchProposal> FindMatches(IReadOnlyCollection<QueuedPlayer> queue, GameMode mode, DateTime nowUtc)
    {
        var size = mode.PlayersPerMatch();
        var pool = queue.OrderBy(p => p.JoinedAtUtc).ToList(); // longest waiting first
        var used = new HashSet<Guid>();
        var proposals = new List<MatchProposal>();

        foreach (var anchor in pool)
        {
            if (used.Contains(anchor.PlayerId))
                continue;

            var window = options.WindowFor(nowUtc - anchor.JoinedAtUtc);

            var others = pool
                .Where(p => p.PlayerId != anchor.PlayerId && !used.Contains(p.PlayerId))
                .Where(p => Math.Abs(p.Rating - anchor.Rating) <= window)
                .OrderBy(p => Math.Abs(p.Rating - anchor.Rating))
                .ThenBy(p => p.JoinedAtUtc)
                .Take(size - 1)
                .ToList();

            // Not enough players in range yet: the window grows with time
            if (others.Count < size - 1)
                continue;

            var group = new List<QueuedPlayer> { anchor };
            group.AddRange(others);
            foreach (var player in group)
                used.Add(player.PlayerId);

            proposals.Add(SplitTeams(group));
        }

        return proposals;
    }

    // Tries every split into two equal teams and keeps the one with the smallest rating gap
    private static MatchProposal SplitTeams(List<QueuedPlayer> players)
    {
        var teamSize = players.Count / 2;
        var total = players.Sum(p => p.Rating);
        var bestMask = 1;
        var bestDiff = int.MaxValue;

        // Bit 0 is always in team 1, so mirrored splits are not evaluated twice
        for (var mask = 1; mask < 1 << players.Count; mask += 2)
        {
            if (BitOperations.PopCount((uint)mask) != teamSize)
                continue;

            var team1Sum = 0;
            for (var i = 0; i < players.Count; i++)
            {
                if ((mask & (1 << i)) != 0)
                    team1Sum += players[i].Rating;
            }

            var diff = Math.Abs(total - 2 * team1Sum);
            if (diff < bestDiff)
            {
                bestDiff = diff;
                bestMask = mask;
            }
        }

        var team1 = players.Where((_, i) => (bestMask & (1 << i)) != 0).ToList();
        var team2 = players.Where((_, i) => (bestMask & (1 << i)) == 0).ToList();
        return new MatchProposal(team1, team2);
    }
}
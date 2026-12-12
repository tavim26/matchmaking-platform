using Matchmaking.Application.Abstractions;
using Matchmaking.Application.Queue;
using Matchmaking.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Matchmaking.Application.Matches;

public class LockReconciler(IAppDbContext db, IMatchmakingQueue queue)
{
    // Removes Redis match locks that point to matches which are no longer active
    public async Task<int> ReconcileAsync(CancellationToken cancellationToken)
    {
        var locks = await queue.GetMatchLocksAsync();
        if (locks.Count == 0)
            return 0;

        var matchIds = locks.Select(l => l.MatchId).Distinct().ToList();

        var active = (await db.Matches
                .AsNoTracking()
                .Where(m => matchIds.Contains(m.Id)
                            && (m.Status == MatchStatus.PendingAcceptance || m.Status == MatchStatus.InProgress))
                .Select(m => m.Id)
                .ToListAsync(cancellationToken))
            .ToHashSet();

        var stale = locks.Where(l => !active.Contains(l.MatchId)).ToList();

        foreach (var group in stale.GroupBy(l => l.MatchId))
            await queue.ReleaseMatchLocksAsync(group.Select(l => l.PlayerId).ToList(), group.Key);

        return stale.Count;
    }
}
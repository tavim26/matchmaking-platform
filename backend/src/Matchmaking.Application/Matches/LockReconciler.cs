using Matchmaking.Application.Abstractions;
using Matchmaking.Application.Queue;
using Matchmaking.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Matchmaking.Application.Matches;

public class LockReconciler(IAppDbContext db, IMatchmakingQueue queue)
{
   
    public async Task<int> ReconcileAsync(bool releaseMissing, CancellationToken cancellationToken)
    {
        var locks = await queue.GetMatchLocksAsync();
        if (locks.Count == 0)
            return 0;

        var matchIds = locks.Select(l => l.MatchId).Distinct().ToList();

        var statuses = await db.Matches
            .AsNoTracking()
            .Where(m => matchIds.Contains(m.Id))
            .Select(m => new { m.Id, m.Status })
            .ToDictionaryAsync(m => m.Id, m => m.Status, cancellationToken);

        var stale = locks
            .Where(l => statuses.TryGetValue(l.MatchId, out var status)
                ? status is not (MatchStatus.PendingAcceptance or MatchStatus.InProgress)
                : releaseMissing)
            .ToList();

        foreach (var group in stale.GroupBy(l => l.MatchId))
            await queue.ReleaseMatchLocksAsync(group.Select(l => l.PlayerId).ToList(), group.Key);

        return stale.Count;
    }
}
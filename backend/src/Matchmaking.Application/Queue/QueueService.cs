using Matchmaking.Application.Abstractions;
using Matchmaking.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Matchmaking.Application.Queue;

public class QueueService(IAppDbContext db, IMatchmakingQueue queue) : IQueueService
{
    public async Task<JoinQueueResult> JoinAsync(
        Guid playerId, GameMode mode, CancellationToken cancellationToken)
    {
        // The rating comes from the database
        var rating = await db.Players
            .AsNoTracking()
            .Where(p => p.Id == playerId)
            .Select(p => (int?)p.Rating)
            .FirstOrDefaultAsync(cancellationToken);

        if (rating is null)
            return JoinQueueResult.PlayerNotFound;

        var joined = await queue.TryJoinAsync(playerId, mode, rating.Value);
        return joined ? JoinQueueResult.Joined : JoinQueueResult.AlreadyQueued;
    }

    public Task<bool> LeaveAsync(Guid playerId) => queue.LeaveAsync(playerId);

    public Task<QueueStatusDto?> GetStatusAsync(Guid playerId) => queue.GetStatusAsync(playerId);
}
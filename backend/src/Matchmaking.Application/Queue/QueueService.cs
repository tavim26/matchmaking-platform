using Matchmaking.Application.Abstractions;
using Matchmaking.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Matchmaking.Application.Queue;

public class QueueService(IAppDbContext db, IMatchmakingQueue queue) : IQueueService
{
    public async Task<JoinQueueResult> JoinAsync(Guid playerId, GameMode mode, CancellationToken cancellationToken)
    {
        // Rating and suspension come from the database
        var player = await db.Players
            .AsNoTracking()
            .Where(p => p.Id == playerId)
            .Select(p => new { p.Rating, p.SuspendedUntil, p.IsBanned })
            .FirstOrDefaultAsync(cancellationToken);
        

        if (player is null)
            return JoinQueueResult.PlayerNotFound;

        if (player.IsBanned || player.SuspendedUntil > DateTime.UtcNow)
            return JoinQueueResult.Suspended;

        var outcome = await queue.TryJoinAsync(playerId, mode, player.Rating);
        return outcome switch
        {
            QueueJoinOutcome.Joined => JoinQueueResult.Joined,
            QueueJoinOutcome.InMatch => JoinQueueResult.InMatch,
            QueueJoinOutcome.Penalized => JoinQueueResult.Penalized,
            _ => JoinQueueResult.AlreadyQueued
        };
    }

    public Task<bool> LeaveAsync(Guid playerId) => queue.LeaveAsync(playerId);

    public Task<QueueStatusDto?> GetStatusAsync(Guid playerId) => queue.GetStatusAsync(playerId);
}
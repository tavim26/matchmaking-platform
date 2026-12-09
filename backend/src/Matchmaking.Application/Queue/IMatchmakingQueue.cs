using Matchmaking.Domain.Enums;

namespace Matchmaking.Application.Queue;

public record QueueStatusDto(GameMode Mode, DateTime JoinedAtUtc, int PlayersInQueue);

public enum QueueJoinOutcome
{
    Joined,
    AlreadyQueued,
    InMatch,
    Penalized
}

public interface IMatchmakingQueue
{
    // Atomically checks queue, match and penalty state, then enqueues the player
    Task<QueueJoinOutcome> TryJoinAsync(Guid playerId, GameMode mode, int rating);

    // Returns false when the player was not in a queue
    Task<bool> LeaveAsync(Guid playerId);

    // Returns null when the player is not in a queue
    Task<QueueStatusDto?> GetStatusAsync(Guid playerId);
}
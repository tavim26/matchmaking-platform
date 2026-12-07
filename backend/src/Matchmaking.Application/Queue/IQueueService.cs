using Matchmaking.Domain.Enums;

namespace Matchmaking.Application.Queue;

public enum JoinQueueResult
{
    Joined,
    PlayerNotFound,
    AlreadyQueued
}

public interface IQueueService
{
    Task<JoinQueueResult> JoinAsync(Guid playerId, GameMode mode, CancellationToken cancellationToken);

    Task<bool> LeaveAsync(Guid playerId);

    Task<QueueStatusDto?> GetStatusAsync(Guid playerId);
}
using Matchmaking.Domain.Enums;

namespace Matchmaking.Application.Queue;

public record QueueStatusDto(GameMode Mode, DateTime JoinedAtUtc, int PlayersInQueue);

public record MatchLock(Guid PlayerId, Guid MatchId);

// Outcome of the atomic join in the queue store
public enum QueueJoinOutcome
{
    Joined,
    AlreadyQueued,
    InMatch,
    Penalized
}

// Outcome returned to the API
public enum JoinQueueResult
{
    Joined,
    PlayerNotFound,
    AlreadyQueued,
    InMatch,
    Penalized,
    Suspended
}
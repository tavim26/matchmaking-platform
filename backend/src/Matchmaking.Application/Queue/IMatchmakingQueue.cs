using Matchmaking.Application.Matching;
using Matchmaking.Domain.Enums;

namespace Matchmaking.Application.Queue;

public record QueueStatusDto(GameMode Mode, DateTime JoinedAtUtc, int PlayersInQueue);

public record MatchLock(Guid PlayerId, Guid MatchId);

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
    
    
    // Snapshot of the waiting players of one mode
    Task<IReadOnlyList<QueuedPlayer>> GetQueuedPlayersAsync(GameMode mode);
    

    // All-or-nothing: removes the players from the queue and marks them as in a match.
    // Returns false if any of them is no longer queued for this mode.
    Task<bool> TryLockForMatchAsync(IReadOnlyCollection<Guid> playerIds, GameMode mode, Guid matchId);

    
    // Puts players back in the queue keeping their original join time 
    Task RequeueAsync(IReadOnlyCollection<QueuedPlayer> players, GameMode mode);
    
    
    // Frees the match lock of the given players, but only where it still points to this match
    Task ReleaseMatchLocksAsync(IReadOnlyCollection<Guid> playerIds, Guid matchId);
    
    
    // Frees the players match lock and blocks them from queueing for the given time
    Task PenalizeAsync(IReadOnlyCollection<Guid> playerIds, TimeSpan duration);
    
    
    // All player-to-match locks currently stored in Redis
    Task<IReadOnlyList<MatchLock>> GetMatchLocksAsync();
    
}
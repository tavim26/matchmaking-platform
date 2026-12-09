using Matchmaking.Application.Queue;
using Matchmaking.Domain.Enums;
using StackExchange.Redis;

namespace Matchmaking.Infrastructure.Queue;

public class RedisMatchmakingQueue(IConnectionMultiplexer redis) : IMatchmakingQueue
{
    private static string PlayerKey(Guid playerId) => $"queue:player:{playerId}";
    private static string RatingKey(GameMode mode) => $"queue:{mode}:rating";
    private static string JoinedKey(GameMode mode) => $"queue:{mode}:joined";
    private static string PlayerMatchKey(Guid playerId) => $"player:{playerId}:match";
    private static string PlayerPenaltyKey(Guid playerId) => $"player:{playerId}:penalty";
    
    
    // Returns 0 = joined, 1 = already queued, 2 = in a match, 3 = penalized
    private static readonly LuaScript JoinScript = LuaScript.Prepare("""
                                                                     if redis.call('EXISTS', @queuedKey) == 1 then return 1 end
                                                                     if redis.call('EXISTS', @matchKey) == 1 then return 2 end
                                                                     if redis.call('EXISTS', @penaltyKey) == 1 then return 3 end
                                                                     redis.call('SET', @queuedKey, @mode)
                                                                     redis.call('ZADD', @ratingKey, @rating, @member)
                                                                     redis.call('ZADD', @joinedKey, @joinedAt, @member)
                                                                     return 0
                                                                     """);

    public async Task<QueueJoinOutcome> TryJoinAsync(Guid playerId, GameMode mode, int rating)
    {
        var db = redis.GetDatabase();

        var result = await db.ScriptEvaluateAsync(JoinScript, new
        {
            queuedKey = (RedisKey)PlayerKey(playerId),
            matchKey = (RedisKey)PlayerMatchKey(playerId),
            penaltyKey = (RedisKey)PlayerPenaltyKey(playerId),
            ratingKey = (RedisKey)RatingKey(mode),
            joinedKey = (RedisKey)JoinedKey(mode),
            mode = mode.ToString(),
            rating,
            member = playerId.ToString(),
            joinedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
        });

        return (int)result switch
        {
            0 => QueueJoinOutcome.Joined,
            2 => QueueJoinOutcome.InMatch,
            3 => QueueJoinOutcome.Penalized,
            _ => QueueJoinOutcome.AlreadyQueued
        };
    }

    public async Task<bool> LeaveAsync(Guid playerId)
    {
        var db = redis.GetDatabase();

        var storedMode = await db.StringGetAsync(PlayerKey(playerId));
        if (storedMode.IsNullOrEmpty || !Enum.TryParse<GameMode>(storedMode.ToString(), out var mode))
            return false;

        var member = playerId.ToString();
        var transaction = db.CreateTransaction();
        // Abort if the player left or was matched since we read the mode
        transaction.AddCondition(Condition.StringEqual(PlayerKey(playerId), storedMode));

        _ = transaction.KeyDeleteAsync(PlayerKey(playerId));
        _ = transaction.SortedSetRemoveAsync(RatingKey(mode), member);
        _ = transaction.SortedSetRemoveAsync(JoinedKey(mode), member);

        return await transaction.ExecuteAsync();
    }

    public async Task<QueueStatusDto?> GetStatusAsync(Guid playerId)
    {
        var db = redis.GetDatabase();

        var storedMode = await db.StringGetAsync(PlayerKey(playerId));
        if (storedMode.IsNullOrEmpty || !Enum.TryParse<GameMode>(storedMode.ToString(), out var mode))
            return null;

        var joinedAtMs = await db.SortedSetScoreAsync(JoinedKey(mode), playerId.ToString());
        if (joinedAtMs is null)
            return null;

        var playersInQueue = await db.SortedSetLengthAsync(RatingKey(mode));
        var joinedAt = DateTimeOffset.FromUnixTimeMilliseconds((long)joinedAtMs.Value).UtcDateTime;

        return new QueueStatusDto(mode, joinedAt, (int)playersInQueue);
    }
}
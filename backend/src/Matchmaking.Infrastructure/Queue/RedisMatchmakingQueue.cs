using Matchmaking.Application.Queue;
using Matchmaking.Domain.Enums;
using StackExchange.Redis;

namespace Matchmaking.Infrastructure.Queue;

public class RedisMatchmakingQueue(IConnectionMultiplexer redis) : IMatchmakingQueue
{
    private static string PlayerKey(Guid playerId) => $"queue:player:{playerId}";
    private static string RatingKey(GameMode mode) => $"queue:{mode}:rating";
    private static string JoinedKey(GameMode mode) => $"queue:{mode}:joined";

    public async Task<bool> TryJoinAsync(Guid playerId, GameMode mode, int rating)
    {
        var db = redis.GetDatabase();
        var member = playerId.ToString();
        var joinedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        var transaction = db.CreateTransaction();

        // The transaction only runs if the player is not already queued
        transaction.AddCondition(Condition.KeyNotExists(PlayerKey(playerId)));

        _ = transaction.StringSetAsync(PlayerKey(playerId), mode.ToString());
        _ = transaction.SortedSetAddAsync(RatingKey(mode), member, rating);
        _ = transaction.SortedSetAddAsync(JoinedKey(mode), member, joinedAt);

        return await transaction.ExecuteAsync();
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
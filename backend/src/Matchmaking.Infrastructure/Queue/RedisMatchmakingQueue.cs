using Matchmaking.Application.Matching;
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
    
    // KEYS: rating set, joined set, then (queue key, match key) for every player
    // ARGV: mode, match id, then every player id
    private const string LockScript = """
                                      local mode = ARGV[1]
                                      local matchId = ARGV[2]
                                      local count = #ARGV - 2
                                      for i = 1, count do
                                          if redis.call('GET', KEYS[1 + 2 * i]) ~= mode then return 0 end
                                      end
                                      for i = 1, count do
                                          local member = ARGV[2 + i]
                                          redis.call('DEL', KEYS[1 + 2 * i])
                                          redis.call('ZREM', KEYS[1], member)
                                          redis.call('ZREM', KEYS[2], member)
                                          redis.call('SET', KEYS[2 + 2 * i], matchId)
                                      end
                                      return 1
                                      """;
    
    // KEYS: match key of every player. ARGV: match id
    private const string ReleaseScript = """
                                         for i = 1, #KEYS do
                                             if redis.call('GET', KEYS[i]) == ARGV[1] then redis.call('DEL', KEYS[i]) end
                                         end
                                         return 1
                                         """;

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
    
    
    public async Task<IReadOnlyList<QueuedPlayer>> GetQueuedPlayersAsync(GameMode mode)
    {
        var db = redis.GetDatabase();

        var ratingsTask = db.SortedSetRangeByRankWithScoresAsync(RatingKey(mode));
        var joinedTask = db.SortedSetRangeByRankWithScoresAsync(JoinedKey(mode));

        var ratings = await ratingsTask;
        var joined = (await joinedTask).ToDictionary(e => e.Element.ToString(), e => e.Score);

        // A player who left between the two reads is simply skipped
        return ratings
            .Where(r => joined.ContainsKey(r.Element.ToString()))
            .Select(r => new QueuedPlayer(
                Guid.Parse(r.Element.ToString()),
                (int)r.Score,
                DateTimeOffset.FromUnixTimeMilliseconds((long)joined[r.Element.ToString()]).UtcDateTime))
            .ToList();
    }

    public async Task<bool> TryLockForMatchAsync(IReadOnlyCollection<Guid> playerIds, GameMode mode, Guid matchId)
    {
        var db = redis.GetDatabase();

        var keys = new List<RedisKey> { RatingKey(mode), JoinedKey(mode) };
        var args = new List<RedisValue> { mode.ToString(), matchId.ToString() };
        foreach (var id in playerIds)
        {
            keys.Add(PlayerKey(id));
            keys.Add(PlayerMatchKey(id));
            args.Add(id.ToString());
        }

        var result = await db.ScriptEvaluateAsync(LockScript, keys.ToArray(), args.ToArray());
        return (int)result == 1;
    }

    
    public async Task RequeueAsync(IReadOnlyCollection<QueuedPlayer> players, GameMode mode)
    {
        var db = redis.GetDatabase();
        var transaction = db.CreateTransaction();

        foreach (var player in players)
        {
            var member = player.PlayerId.ToString();
            var joinedAt = new DateTimeOffset(player.JoinedAtUtc).ToUnixTimeMilliseconds();

            _ = transaction.KeyDeleteAsync(PlayerMatchKey(player.PlayerId));
            _ = transaction.StringSetAsync(PlayerKey(player.PlayerId), mode.ToString());
            _ = transaction.SortedSetAddAsync(RatingKey(mode), member, player.Rating);
            _ = transaction.SortedSetAddAsync(JoinedKey(mode), member, joinedAt);
        }

        await transaction.ExecuteAsync();
    }
    
    
    public async Task ReleaseMatchLocksAsync(IReadOnlyCollection<Guid> playerIds, Guid matchId)
    {
        var db = redis.GetDatabase();
        var keys = playerIds.Select(id => (RedisKey)PlayerMatchKey(id)).ToArray();

        await db.ScriptEvaluateAsync(ReleaseScript, keys, [matchId.ToString()]);
    }
    
    
    public async Task PenalizeAsync(IReadOnlyCollection<Guid> playerIds, TimeSpan duration)
    {
        var db = redis.GetDatabase();
        var transaction = db.CreateTransaction();

        foreach (var id in playerIds)
        {
            _ = transaction.KeyDeleteAsync(PlayerMatchKey(id));
            _ = transaction.StringSetAsync(PlayerPenaltyKey(id), "1", duration);
        }

        await transaction.ExecuteAsync();
    }
    
    
    public async Task<IReadOnlyList<MatchLock>> GetMatchLocksAsync()
    {
        var db = redis.GetDatabase();
        var locks = new List<MatchLock>();

        foreach (var endpoint in redis.GetEndPoints())
        {
            var server = redis.GetServer(endpoint);
            if (!server.IsConnected || server.IsReplica)
                continue;

            await foreach (var key in server.KeysAsync(pattern: "player:*:match"))
            {
                var parts = key.ToString().Split(':');
                var value = await db.StringGetAsync(key);

                if (parts.Length == 3 && Guid.TryParse(parts[1], out var playerId) && Guid.TryParse(value.ToString(), out var matchId))
                    locks.Add(new MatchLock(playerId, matchId));
            }
        }

        return locks;
    }
}
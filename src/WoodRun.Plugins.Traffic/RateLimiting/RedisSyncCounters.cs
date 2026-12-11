using System.Collections.Concurrent;
using System.Globalization;
using WoodRun.Pdk.Redis;

namespace WoodRun.Plugins.Traffic.RateLimiting;

internal sealed class RedisSyncCounters(RedisCounters realtime, RedisPool pool, TimeProvider time)
{
    private const string SyncScript = """
        local key, value, expiration = KEYS[1], tonumber(ARGV[1]), ARGV[2]
        local exists = redis.call("exists", key)
        redis.call("incrby", key, value)
        if not exists or exists == 0 then
          redis.call("expireat", key, expiration)
        end
        """;

    private readonly ConcurrentDictionary<string, CachedUsage> _usage = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, long> _delta = new(StringComparer.Ordinal);
    private int _syncPending;

    public async Task<long> UsageAsync(RedisSettings settings, string key, long periodStartSeconds, long expiration, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow().ToUnixTimeSeconds();
        if (_usage.TryGetValue(key, out var cached))
        {
            if (cached.ExpiresAt > now)
            {
                return cached.Usage + _delta.GetValueOrDefault(key);
            }

            _usage[key] = new CachedUsage(0, periodStartSeconds + expiration);
            _delta[key] = 0;
            return 0;
        }

        var usage = await realtime.UsageAsync(settings, key, expiration, cancellationToken);
        _usage[key] = new CachedUsage(usage, periodStartSeconds + expiration);
        _delta[key] = -1;
        return usage;
    }

    public void Increment(RedisSettings settings, string key, long value, double syncRate)
    {
        _delta.AddOrUpdate(key, value, (_, existing) => existing + value);
        if (Interlocked.Exchange(ref _syncPending, 1) == 0)
        {
            _ = SyncLaterAsync(settings, syncRate);
        }
    }

    private async Task SyncLaterAsync(RedisSettings settings, double syncRate)
    {
        await Task.Delay(TimeSpan.FromSeconds(syncRate), time);
        Interlocked.Exchange(ref _syncPending, 0);
        var deltas = _delta.ToArray();
        try
        {
            await pool.UseAsync(settings, async connection =>
            {
                foreach (var (key, delta) in deltas)
                {
                    var expireAt = _usage.TryGetValue(key, out var cached) ? cached.ExpiresAt : time.GetUtcNow().ToUnixTimeSeconds();
                    await connection.SendAsync(["EVAL", SyncScript, "1", key, delta.ToString(CultureInfo.InvariantCulture), expireAt.ToString(CultureInfo.InvariantCulture)], CancellationToken.None);
                }

                return true;
            }, CancellationToken.None);
        }
        catch (Exception exception) when (exception is IOException or System.Net.Sockets.SocketException or OperationCanceledException)
        {
            deltas = [];
        }

        _usage.Clear();
        _delta.Clear();
    }

    private readonly record struct CachedUsage(long Usage, long ExpiresAt);
}

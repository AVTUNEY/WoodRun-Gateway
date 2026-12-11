using System.Globalization;
using WoodRun.Pdk.Redis;

namespace WoodRun.Plugins.Traffic.RateLimiting;

internal sealed class RedisCounters(RedisPool pool)
{
    private const string IncrementScript = """
        local cache_key, expiration = KEYS[1], ARGV[1]
        local result_incr = redis.call("incr", cache_key)
        if result_incr == 1 then
          redis.call("expire", cache_key, expiration)
        end
        return result_incr - 1
        """;

    public Task<long> UsageAsync(RedisSettings settings, string key, long expiration, CancellationToken cancellationToken) =>
        pool.UseAsync(settings, async connection =>
        {
            var reply = await connection.SendAsync(["EVAL", IncrementScript, "1", key, expiration.ToString(CultureInfo.InvariantCulture)], cancellationToken);
            return reply.IsError ? throw new IOException(reply.Error) : reply.Number ?? 0;
        }, cancellationToken);
}

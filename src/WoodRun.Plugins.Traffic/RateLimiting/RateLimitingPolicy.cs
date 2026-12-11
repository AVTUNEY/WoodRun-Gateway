using WoodRun.Core.Counters;
using WoodRun.Pdk.Redis;

namespace WoodRun.Plugins.Traffic.RateLimiting;

internal sealed class RateLimitingPolicy(LocalCounters local, RedisCounters redis, RedisSyncCounters redisSync, IClusterCounters? cluster)
{
    public const string Cluster = "cluster";

    private const string RedisPolicy = "redis";
    private const double Realtime = -1;
    private const string NoDatabase = "the cluster rate-limiting policy needs a database";

    public async Task<long> UsageAsync(RateLimitingConfig config, RateLimitingScope scope, string identifier, string period, long nowMilliseconds, CancellationToken cancellationToken)
    {
        if (config.Policy == Cluster)
        {
            var counters = cluster ?? throw new InvalidOperationException(NoDatabase);
            return await counters.UsageAsync(ClusterKey(scope, identifier, period, nowMilliseconds), cancellationToken);
        }

        var key = scope.Key(identifier, period, nowMilliseconds);
        if (config.Policy != RedisPolicy)
        {
            return local.Get(key);
        }

        var expiration = RateLimitPeriods.Expiration(period);
        return config.SyncRate == Realtime
            ? await redis.UsageAsync(config.Redis, key, expiration, cancellationToken)
            : await redisSync.UsageAsync(config.Redis, key, RateLimitPeriods.Start(period, nowMilliseconds) / 1000, expiration, cancellationToken);
    }

    public void Increment(RateLimitingConfig config, RateLimitingScope scope, string identifier, IReadOnlyList<(string Period, double Limit)> limits, long nowMilliseconds)
    {
        if (config.Policy == Cluster)
        {
            _ = IncrementClusterAsync(scope, identifier, limits, nowMilliseconds);
            return;
        }

        foreach (var (period, _) in limits)
        {
            var key = scope.Key(identifier, period, nowMilliseconds);
            if (config.Policy != RedisPolicy)
            {
                local.Increment(key, 1, RateLimitPeriods.Expiration(period));
            }
            else if (config.SyncRate != Realtime)
            {
                redisSync.Increment(config.Redis, key, 1, config.SyncRate);
            }
        }
    }

    public static RedisSettings Redis(RateLimitingConfig config) => config.Redis;

    private async Task IncrementClusterAsync(RateLimitingScope scope, string identifier, IReadOnlyList<(string Period, double Limit)> limits, long nowMilliseconds)
    {
        if (cluster is null)
        {
            return;
        }

        var keys = limits.Select(limit => ClusterKey(scope, identifier, limit.Period, nowMilliseconds)).ToList();
        try
        {
            await cluster.IncrementAsync(keys, 1, CancellationToken.None);
        }
        catch (Exception exception) when (exception is IOException or TimeoutException or System.Data.Common.DbException)
        {
            return;
        }
    }

    private static ClusterCounterKey ClusterKey(RateLimitingScope scope, string identifier, string period, long nowMilliseconds) =>
        new(identifier, period, RateLimitPeriods.Start(period, nowMilliseconds) / 1000, scope.ServiceId, scope.RouteId, RateLimitPeriods.Expiration(period));
}

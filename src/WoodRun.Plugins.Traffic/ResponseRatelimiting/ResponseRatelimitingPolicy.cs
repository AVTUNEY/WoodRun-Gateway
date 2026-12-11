using System.Globalization;
using Microsoft.Extensions.Logging;
using WoodRun.Core.Counters;
using WoodRun.Plugins.Traffic.RateLimiting;

namespace WoodRun.Plugins.Traffic.ResponseRatelimiting;

internal sealed class ResponseRatelimitingPolicy(LocalCounters local, ResponseRatelimitingRedisCounters redis, IClusterCounters? cluster, ILogger logger)
{
    public const string Cluster = "cluster";
    public const string Redis = "redis";

    private const string NoDatabase = "the cluster response rate-limiting policy needs a database";

    private static readonly string[] _periods = ["second", "minute", "hour", "day", "month", "year"];

    public ValueTask<long> UsageAsync(ResponseRatelimitingConfig config, RateLimitingScope scope, string identifier, string name, string period, long nowMilliseconds, CancellationToken cancellationToken) => config.Policy switch
    {
        Cluster => new((cluster ?? throw new InvalidOperationException(NoDatabase)).UsageAsync(ClusterKey(scope, identifier, name, period, nowMilliseconds), cancellationToken)),
        Redis => new(redis.UsageAsync(config.Redis, Key(scope, identifier, name, period, nowMilliseconds), cancellationToken)),
        _ => new(local.Get(Key(scope, identifier, name, period, nowMilliseconds))),
    };

    public void Increment(ResponseRatelimitingConfig config, RateLimitingScope scope, string identifier, string name, long nowMilliseconds, double value)
    {
        var amount = (long)value;
        switch (config.Policy)
        {
            case Cluster:
                _ = IncrementClusterAsync(scope, identifier, name, nowMilliseconds, amount);
                break;
            case Redis:
                _ = IncrementRedisAsync(config, scope, identifier, name, nowMilliseconds, amount);
                break;
            default:
                foreach (var period in _periods)
                {
                    local.Increment(Key(scope, identifier, name, period, nowMilliseconds), amount, RateLimitPeriods.Expiration(period));
                }

                break;
        }
    }

    public static string Key(RateLimitingScope scope, string identifier, string name, string period, long nowMilliseconds) =>
        string.Create(CultureInfo.InvariantCulture, $"response-ratelimit:{scope.RouteId}:{scope.ServiceId}:{identifier}:{RateLimitPeriods.Start(period, nowMilliseconds)}:{name}:{period}");

    public static ClusterCounterKey ClusterKey(RateLimitingScope scope, string identifier, string name, string period, long nowMilliseconds) =>
        new(identifier, name + "_" + period, RateLimitPeriods.Start(period, nowMilliseconds) / 1000, scope.ServiceId, scope.RouteId, RateLimitPeriods.Expiration(period));

    private async Task IncrementClusterAsync(RateLimitingScope scope, string identifier, string name, long nowMilliseconds, long amount)
    {
        if (cluster is null)
        {
            ResponseRatelimitingLog.IncrementFailed(logger, Cluster, NoDatabase);
            return;
        }

        try
        {
            await cluster.IncrementAsync([.. _periods.Select(period => ClusterKey(scope, identifier, name, period, nowMilliseconds))], amount, CancellationToken.None);
        }
        catch (Exception exception) when (ResponseRatelimitingFaults.IsStorageFault(exception))
        {
            ResponseRatelimitingLog.IncrementFailed(logger, Cluster, exception.Message);
        }
    }

    private async Task IncrementRedisAsync(ResponseRatelimitingConfig config, RateLimitingScope scope, string identifier, string name, long nowMilliseconds, long amount)
    {
        try
        {
            await redis.IncrementAsync(config.Redis, [.. _periods.Select(period => (Key(scope, identifier, name, period, nowMilliseconds), RateLimitPeriods.Expiration(period)))], amount, CancellationToken.None);
        }
        catch (Exception exception) when (ResponseRatelimitingFaults.IsStorageFault(exception))
        {
            ResponseRatelimitingLog.IncrementFailed(logger, Redis, exception.Message);
        }
    }
}

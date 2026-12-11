using WoodRun.Core.Counters;
using WoodRun.Pdk.Redis;
using WoodRun.Plugins.Traffic.RateLimiting;

namespace WoodRun.Plugins.Traffic.Tests.RateLimiting;

public sealed class ClusterPolicyTests
{
    private static readonly RateLimitingScope _scope = new("route-id", RateLimitingScope.EmptyUuid);
    private static readonly RateLimitingConfig _cluster = new() { Hour = 5, Policy = RateLimitingPolicy.Cluster };
    private const long Now = 1796889723000;

    [Fact]
    public async Task Without_a_database_the_cluster_policy_fails_like_the_reference()
    {
        var policy = Policy(null);

        await Assert.ThrowsAsync<InvalidOperationException>(() => policy.UsageAsync(_cluster, _scope, "client", "hour", Now, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Counts_per_period_start_with_the_plugin_scope()
    {
        var counters = new RecordingCounters();
        var policy = Policy(counters);

        var usage = await policy.UsageAsync(_cluster, _scope, "client", "hour", Now, TestContext.Current.CancellationToken);
        policy.Increment(_cluster, _scope, "client", [("hour", 5), ("day", 10)], Now);

        Assert.Equal(3, usage);
        var key = Assert.Single(counters.Read);
        Assert.Equal(new ClusterCounterKey("client", "hour", 1796889600, RateLimitingScope.EmptyUuid, "route-id", 3600), key);
        Assert.Equal(["hour", "day"], counters.Incremented.Select(static incremented => incremented.Period));
    }

    private static RateLimitingPolicy Policy(IClusterCounters? counters)
    {
        var time = TimeProvider.System;
        var redis = new RedisCounters(new RedisPool());
        return new RateLimitingPolicy(new LocalCounters(time), redis, new RedisSyncCounters(redis, new RedisPool(), time), counters);
    }

    private sealed class RecordingCounters : IClusterCounters
    {
        public List<ClusterCounterKey> Read { get; } = [];

        public List<ClusterCounterKey> Incremented { get; } = [];

        public Task<long> UsageAsync(ClusterCounterKey key, CancellationToken cancellationToken)
        {
            Read.Add(key);
            return Task.FromResult(3L);
        }

        public Task IncrementAsync(IReadOnlyList<ClusterCounterKey> keys, long value, CancellationToken cancellationToken)
        {
            Incremented.AddRange(keys);
            return Task.CompletedTask;
        }
    }
}

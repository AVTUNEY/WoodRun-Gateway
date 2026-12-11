using Microsoft.Extensions.Logging.Abstractions;
using WoodRun.Core.Counters;
using WoodRun.Pdk.Redis;
using WoodRun.Plugins.Traffic.RateLimiting;
using WoodRun.Plugins.Traffic.ResponseRatelimiting;

namespace WoodRun.Plugins.Traffic.Tests.ResponseRatelimiting;

public sealed class ResponseRatelimitingPoliciesTests
{
    private const long Timestamp = 1424217600000;
    private const string Identifier = "6b0cbd0c-1c4d-4b6e-9a62-1e3f1f5a7c11";

    private static readonly string[] _periods = ["second", "minute", "hour", "day", "month", "year"];
    private static readonly RateLimitingScope _scope = new("0f7c4f37-41f5-4d58-a54c-1d7b2a0a7a01", "0f7c4f37-41f5-4d58-a54c-1d7b2a0a7a02");

    [Theory(DisplayName = "Plugin: response-ratelimiting (policies) cluster should return 0 when ratelimiting metrics are not existing")]
    [InlineData("cluster")]
    [InlineData("local")]
    public async Task Returns_zero_without_metrics(string policyName)
    {
        var policy = Policy(new ResponseRatelimitingClusterCounters());

        foreach (var period in _periods)
        {
            Assert.Equal(0, await Usage(policy, policyName, period, Timestamp));
        }
    }

    [Theory(DisplayName = "Plugin: response-ratelimiting (policies) cluster should increment ratelimiting metrics with the given period")]
    [InlineData("cluster")]
    [InlineData("local")]
    public async Task Increments_every_period(string policyName)
    {
        var policy = Policy(new ResponseRatelimitingClusterCounters());
        var config = new ResponseRatelimitingConfig { Policy = policyName };

        await IncrementAsync(policy, config, Timestamp);
        foreach (var period in _periods)
        {
            Assert.Equal(1, await Usage(policy, policyName, period, Timestamp));
        }

        await IncrementAsync(policy, config, Timestamp);
        foreach (var period in _periods)
        {
            Assert.Equal(2, await Usage(policy, policyName, period, Timestamp));
        }

        await IncrementAsync(policy, config, Timestamp + 1000);
        foreach (var period in _periods)
        {
            Assert.Equal(period == "second" ? 1 : 3, await Usage(policy, policyName, period, Timestamp + 1000));
        }
    }

    [Fact]
    public void Cluster_keys_carry_the_limit_name_and_the_plugin_scope() =>
        Assert.Equal(
            new ClusterCounterKey(Identifier, "video_hour", 1424217600, _scope.ServiceId, _scope.RouteId, 3600),
            ResponseRatelimitingPolicy.ClusterKey(_scope, Identifier, "video", "hour", Timestamp + 1234));

    [Fact]
    public void Local_and_redis_keys_follow_the_reference_layout() =>
        Assert.Equal(
            $"response-ratelimit:{_scope.RouteId}:{_scope.ServiceId}:{Identifier}:1424217600000:video:minute",
            ResponseRatelimitingPolicy.Key(_scope, Identifier, "video", "minute", Timestamp + 1234));

    [Fact]
    public async Task Cluster_without_a_database_fails_like_the_reference()
    {
        var policy = new ResponseRatelimitingPolicy(new LocalCounters(TimeProvider.System), new ResponseRatelimitingRedisCounters(new RedisPool()), null, NullLogger.Instance);

        await Assert.ThrowsAsync<InvalidOperationException>(async () => await Usage(policy, "cluster", "second", Timestamp));
    }

    private static ResponseRatelimitingPolicy Policy(IClusterCounters counters) =>
        new(new LocalCounters(new ResponseRatelimitingClock()), new ResponseRatelimitingRedisCounters(new RedisPool()), counters, NullLogger.Instance);

    private static async Task<long> Usage(ResponseRatelimitingPolicy policy, string policyName, string period, long now) =>
        await policy.UsageAsync(new ResponseRatelimitingConfig { Policy = policyName }, _scope, Identifier, "video", period, now, TestContext.Current.CancellationToken);

    private static async Task IncrementAsync(ResponseRatelimitingPolicy policy, ResponseRatelimitingConfig config, long now)
    {
        policy.Increment(config, _scope, Identifier, "video", now, 1);
        await Task.Yield();
    }
}

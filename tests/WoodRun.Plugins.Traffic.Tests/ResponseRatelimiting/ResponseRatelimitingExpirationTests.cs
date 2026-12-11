using System.Net;
using static WoodRun.Plugins.Traffic.Tests.ResponseRatelimiting.ResponseRatelimitingConfigs;
using static WoodRun.Plugins.Traffic.Tests.ResponseRatelimiting.ResponseRatelimitingLimitCheck;

namespace WoodRun.Plugins.Traffic.Tests.ResponseRatelimiting;

public sealed class ResponseRatelimitingExpirationTests
{
    [Theory(DisplayName = "Plugin: response-ratelimiting (expirations) expires a counter")]
    [MemberData(nameof(Policies), MemberType = typeof(ResponseRatelimitingConfigs))]
    public async Task Expires_a_counter(string policy)
    {
        await using var environment = await ResponseRatelimitingEnvironment.StartAsync((upstream, redis) =>
            Gateway(Service("echo", Echo(upstream), Route("expire1", "expire1.test", Plugin(policy, redis, """{"video":{"second":6}}""")))));
        var gateway = environment.Gateway;

        var first = await gateway.GetAsync("expire1.test", ResponseRatelimitingGateway.Limit("video=1"));
        Assert.Equal(HttpStatusCode.OK, first.Status);
        Assert.Equal(Iterations, first.Number(LimitVideoSecond));
        Assert.Equal(Iterations - 1, first.Number(RemainingVideoSecond));

        gateway.Clock.Advance(TimeSpan.FromSeconds(1));

        var second = await gateway.GetAsync("expire1.test", ResponseRatelimitingGateway.Limit("video=1"));
        Assert.Equal(HttpStatusCode.OK, second.Status);
        Assert.Equal(Iterations, second.Number(LimitVideoSecond));
        Assert.Equal(Iterations - 1, second.Number(RemainingVideoSecond));
    }
}

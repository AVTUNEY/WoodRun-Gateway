using System.Globalization;
using System.Net;
using static WoodRun.Plugins.Traffic.Tests.ResponseRatelimiting.ResponseRatelimitingConfigs;
using static WoodRun.Plugins.Traffic.Tests.ResponseRatelimiting.ResponseRatelimitingLimitCheck;

namespace WoodRun.Plugins.Traffic.Tests.ResponseRatelimiting;

public sealed class ResponseRatelimitingGlobalTests
{
    [Theory(DisplayName = "Plugin: response-ratelimiting (access - global) blocks if exceeding limit")]
    [MemberData(nameof(Policies), MemberType = typeof(ResponseRatelimitingConfigs))]
    public async Task Blocks_if_exceeding_limit(string policy)
    {
        await using var environment = await ResponseRatelimitingEnvironment.StartAsync((upstream, redis) => Gateway(
            Service("echo", Echo(upstream), NumberedRoutes()),
            plugins: Plugin(policy, redis, """{"video":{"second":6}}""")));
        var gateway = environment.Gateway;
        for (var index = 1; index <= Iterations; index++)
        {
            var host = string.Create(CultureInfo.InvariantCulture, $"test{index}.test");
            Assert.Equal(HttpStatusCode.OK, (await gateway.GetAsync(host, ResponseRatelimitingGateway.Limit("video=1"))).Status);
        }

        await gateway.WaitForRemainingAsync("test1.test", "/response-headers", new Dictionary<string, double> { [RemainingVideoSecond] = 0 });

        var response = await gateway.GetAsync("test1.test", ResponseRatelimitingGateway.Limit("video=1"));
        Assert.Equal(HttpStatusCode.TooManyRequests, response.Status);
        Assert.Equal(0, response.Number(RemainingVideoSecond));
        Assert.Equal(Iterations, response.Number(LimitVideoSecond));
    }
}

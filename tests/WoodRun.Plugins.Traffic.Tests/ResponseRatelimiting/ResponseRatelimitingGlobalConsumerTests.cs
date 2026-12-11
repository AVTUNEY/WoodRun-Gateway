using static WoodRun.Plugins.Traffic.Tests.ResponseRatelimiting.ResponseRatelimitingConfigs;

namespace WoodRun.Plugins.Traffic.Tests.ResponseRatelimiting;

public sealed class ResponseRatelimitingGlobalConsumerTests
{
    [Theory(DisplayName = "Plugin: response-ratelimiting (access - global for single consumer) blocks when the consumer exceeds their quota, no matter what service/route used")]
    [MemberData(nameof(Policies), MemberType = typeof(ResponseRatelimitingConfigs))]
    public async Task Blocks_the_consumer_on_every_route(string policy)
    {
        await using var environment = await ResponseRatelimitingEnvironment.StartAsync((upstream, redis) => Gateway(
            Service("echo", Echo(upstream), NumberedRoutes()),
            Consumer(ThirdConsumerId, "provider_126", "apikey126"),
            """{"name":"key-auth"},""" + Plugin(policy, redis, """{"video":{"second":6}}""", scope: $"\"consumer\":\"{ThirdConsumerId}\",")));

        await ResponseRatelimitingLimitCheck.BlocksAfterLimitAsync(environment.Gateway, "test{0}.test", Iterations, "apikey126");
    }
}

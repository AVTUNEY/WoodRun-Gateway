using static WoodRun.Plugins.Traffic.Tests.ResponseRatelimiting.ResponseRatelimitingLimitCheck;

namespace WoodRun.Plugins.Traffic.Tests.ResponseRatelimiting;

public sealed class ResponseRatelimitingWithAuthenticationTests
{
    public static TheoryData<string> Policies => ResponseRatelimitingConfigs.Policies;

    [Theory(DisplayName = "Plugin: response-ratelimiting (access) With authentication API-specific plugin blocks if exceeding limit and a per consumer & route setting")]
    [MemberData(nameof(Policies))]
    public async Task Blocks_with_a_per_consumer_and_route_setting(string policy)
    {
        await using var environment = await ResponseRatelimitingAccessSetup.StartAsync(policy);

        await BlocksAfterLimitAsync(environment.Gateway, "test3.test", ResponseRatelimitingConfigs.Iterations - 2, "apikey123");
    }

    [Theory(DisplayName = "Plugin: response-ratelimiting (access) With authentication API-specific plugin blocks if exceeding limit and a per route setting")]
    [MemberData(nameof(Policies))]
    public async Task Blocks_with_a_per_route_setting(string policy)
    {
        await using var environment = await ResponseRatelimitingAccessSetup.StartAsync(policy);

        await BlocksAfterLimitAsync(environment.Gateway, "test3.test", ResponseRatelimitingConfigs.Iterations - 3, "apikey124");
    }
}

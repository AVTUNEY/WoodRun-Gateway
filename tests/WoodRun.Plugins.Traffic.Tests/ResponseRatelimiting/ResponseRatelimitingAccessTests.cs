using System.Net;

namespace WoodRun.Plugins.Traffic.Tests.ResponseRatelimiting;

public sealed class ResponseRatelimitingAccessTests
{
    public static TheoryData<string> Policies => ResponseRatelimitingConfigs.Policies;

    [Theory(DisplayName = "Plugin: response-ratelimiting (access) should block on first violation")]
    [MemberData(nameof(Policies))]
    public async Task Blocks_on_first_violation(string policy)
    {
        await using var environment = await ResponseRatelimitingAccessSetup.StartAsync(policy);
        var gateway = environment.Gateway;

        Assert.Equal(HttpStatusCode.OK, (await gateway.GetAsync("test7.test", ResponseRatelimitingGateway.Limit("video=2, image=4"))).Status);
        await gateway.WaitForRemainingAsync("test7.test", "/response-headers", new Dictionary<string, double> { ["x-ratelimit-remaining-video-second"] = ResponseRatelimitingConfigs.Iterations }, HttpStatusCode.TooManyRequests);

        var response = await gateway.GetAsync("test7.test", ResponseRatelimitingGateway.Limit("video=2"));
        Assert.Equal(HttpStatusCode.TooManyRequests, response.Status);
        Assert.Contains("API rate limit exceeded for 'image'", response.Message, StringComparison.Ordinal);
    }

    [Theory(DisplayName = "Plugin: response-ratelimiting (access) Config with hide_client_headers does not send rate-limit headers when hide_client_headers==true")]
    [MemberData(nameof(Policies))]
    public async Task Hides_client_headers(string policy)
    {
        await using var environment = await ResponseRatelimitingAccessSetup.StartAsync(policy);

        var response = await environment.Gateway.GetAsync("test9.test", "/status/200");

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.False(response.Headers.ContainsKey("x-ratelimit-remaining-video-second"));
        Assert.False(response.Headers.ContainsKey("x-ratelimit-limit-video-second"));
    }

    [Theory]
    [MemberData(nameof(Policies))]
    public async Task Removes_the_limit_header_and_ends_the_blocked_response_without_a_body(string policy)
    {
        await using var environment = await ResponseRatelimitingAccessSetup.StartAsync(policy);
        var gateway = environment.Gateway;
        for (var index = 0; index < ResponseRatelimitingConfigs.Iterations; index++)
        {
            var allowed = await gateway.GetAsync("test1.test", ResponseRatelimitingGateway.Limit("video=1"));
            Assert.False(allowed.Headers.ContainsKey("x-woodrun-limit"));
        }

        await gateway.WaitForRemainingAsync("test1.test", "/response-headers", new Dictionary<string, double> { ["x-ratelimit-remaining-video-second"] = 0 });
        var blocked = await gateway.GetAsync("test1.test", ResponseRatelimitingGateway.Limit("video=1"));

        Assert.Equal(HttpStatusCode.TooManyRequests, blocked.Status);
        Assert.Equal("", blocked.Body);
        Assert.Equal("0", blocked.Headers["content-length"]);
        Assert.False(blocked.Headers.ContainsKey("x-woodrun-limit"));
    }
}

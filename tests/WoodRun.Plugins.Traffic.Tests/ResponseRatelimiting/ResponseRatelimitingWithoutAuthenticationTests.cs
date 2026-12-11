using System.Net;
using static WoodRun.Plugins.Traffic.Tests.ResponseRatelimiting.ResponseRatelimitingLimitCheck;

namespace WoodRun.Plugins.Traffic.Tests.ResponseRatelimiting;

public sealed class ResponseRatelimitingWithoutAuthenticationTests
{
    private const int Iterations = ResponseRatelimitingConfigs.Iterations;

    public static TheoryData<string> Policies => ResponseRatelimitingConfigs.Policies;

    [Theory(DisplayName = "Plugin: response-ratelimiting (access) Without authentication (IP address) returns remaining counter")]
    [MemberData(nameof(Policies))]
    public async Task Returns_remaining_counter(string policy)
    {
        await using var environment = await ResponseRatelimitingAccessSetup.StartAsync(policy);
        var gateway = environment.Gateway;
        var n = Iterations / 2;
        for (var index = 0; index < n; index++)
        {
            Assert.Equal(HttpStatusCode.OK, (await gateway.GetAsync("test1.test", ResponseRatelimitingGateway.Limit("video=1"))).Status);
        }

        await gateway.WaitForRemainingAsync("test1.test", "/response-headers", new Dictionary<string, double> { [RemainingVideoSecond] = Iterations - n });

        var response = await gateway.GetAsync("test1.test", ResponseRatelimitingGateway.Limit("video=1"));
        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Equal(Iterations, response.Number(LimitVideoSecond));
        Assert.Equal(Iterations - n - 1, response.Number(RemainingVideoSecond));
    }

    [Theory(DisplayName = "Plugin: response-ratelimiting (access) Without authentication (IP address) returns remaining counter #grpc")]
    [MemberData(nameof(Policies))]
    public async Task Returns_remaining_counter_over_grpc(string policy)
    {
        await using var environment = await ResponseRatelimitingAccessSetup.StartAsync(policy);

        var headers = await environment.Gateway.GrpcHeadersAsync();

        Assert.Matches("^[0-9]+$", headers[LimitVideoSecond]);
        Assert.Matches("^[0-9]+$", headers[RemainingVideoSecond]);
    }

    [Theory(DisplayName = "Plugin: response-ratelimiting (access) Without authentication (IP address) blocks if exceeding limit")]
    [MemberData(nameof(Policies))]
    public async Task Blocks_if_exceeding_limit(string policy)
    {
        await using var environment = await ResponseRatelimitingAccessSetup.StartAsync(policy);

        await BlocksAfterLimitAsync(environment.Gateway, "test1.test", Iterations);
    }

    [Theory(DisplayName = "Plugin: response-ratelimiting (access) Without authentication (IP address) counts against the same service register from different routes")]
    [MemberData(nameof(Policies))]
    public async Task Counts_against_the_same_service_from_different_routes(string policy)
    {
        await using var environment = await ResponseRatelimitingAccessSetup.StartAsync(policy);
        var gateway = environment.Gateway;
        var url = ResponseRatelimitingGateway.Limit("video=1, test=" + Iterations);
        for (var index = 1; index <= Iterations; index++)
        {
            var host = index <= Iterations / 2 ? "test-service1.test" : "test-service2.test";
            Assert.Equal(HttpStatusCode.OK, (await gateway.GetAsync(host, url)).Status);
        }

        await gateway.WaitForRemainingAsync("test-service1.test", "/response-headers", new Dictionary<string, double> { [RemainingVideoSecond] = 0 });

        Assert.Equal(HttpStatusCode.TooManyRequests, (await gateway.GetAsync("test-service1.test", url)).Status);
    }

    [Theory(DisplayName = "Plugin: response-ratelimiting (access) Without authentication (IP address) handles multiple limits")]
    [MemberData(nameof(Policies))]
    public async Task Handles_multiple_limits(string policy)
    {
        await using var environment = await ResponseRatelimitingAccessSetup.StartAsync(policy);
        var gateway = environment.Gateway;
        var n = Iterations / 2;
        var (second, minute) = (Iterations * 2, Iterations * 4);
        for (var index = 0; index < n; index++)
        {
            Assert.Equal(HttpStatusCode.OK, (await gateway.GetAsync("test2.test", ResponseRatelimitingGateway.Limit("video=2, image=1"))).Status);
            (second, minute) = (second - 2, minute - 2);
        }

        var response = await WaitAsync(gateway, second, minute);
        Assert.Equal(Iterations * 2, response.Number("x-ratelimit-limit-video-second"));
        Assert.Equal(second, response.Number("x-ratelimit-remaining-video-second"));
        Assert.Equal(Iterations * 4, response.Number("x-ratelimit-limit-video-minute"));
        Assert.Equal(minute, response.Number("x-ratelimit-remaining-video-minute"));
        Assert.Equal(Iterations, response.Number("x-ratelimit-limit-image-second"));
        Assert.Equal(Iterations - n, response.Number("x-ratelimit-remaining-image-second"));

        for (var index = n + 1; index <= Iterations; index++)
        {
            Assert.Equal(HttpStatusCode.OK, (await gateway.GetAsync("test2.test", ResponseRatelimitingGateway.Limit("video=1, image=1"))).Status);
            (second, minute) = (second - 1, minute - 1);
        }

        response = await WaitAsync(gateway, second, minute);
        Assert.Equal(0, response.Number("x-ratelimit-remaining-image-second"));
        Assert.Equal(minute, response.Number("x-ratelimit-remaining-video-minute"));
        Assert.Equal(second, response.Number("x-ratelimit-remaining-video-second"));

        response = await gateway.GetAsync("test2.test", ResponseRatelimitingGateway.Limit("video=1, image=1"));
        (second, minute) = (second - 1, minute - 1);
        Assert.Equal(0, response.Number("x-ratelimit-remaining-image-second"));
        Assert.Equal(minute, response.Number("x-ratelimit-remaining-video-minute"));
        Assert.Equal(second, response.Number("x-ratelimit-remaining-video-second"));
        Assert.Equal(HttpStatusCode.TooManyRequests, response.Status);
    }

    private static Task<ResponseRatelimitingResponse> WaitAsync(ResponseRatelimitingGateway gateway, int second, int minute) =>
        gateway.WaitForRemainingAsync("test2.test", "/response-headers", new Dictionary<string, double>
        {
            ["x-ratelimit-remaining-video-second"] = second,
            ["x-ratelimit-remaining-video-minute"] = minute,
        });
}

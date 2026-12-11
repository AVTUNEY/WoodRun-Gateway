using System.Net;

namespace WoodRun.Plugins.Traffic.Tests.ResponseRatelimiting;

public sealed class ResponseRatelimitingUpstreamHeadersTests
{
    private const int Iterations = ResponseRatelimitingConfigs.Iterations;
    private const string RemainingImage = "x-ratelimit-remaining-image";
    private const string RemainingVideo = "x-ratelimit-remaining-video";

    public static TheoryData<string> Policies => ResponseRatelimitingConfigs.Policies;

    [Theory(DisplayName = "Plugin: response-ratelimiting (access) Upstream usage headers should append the headers with multiple limits")]
    [MemberData(nameof(Policies))]
    public async Task Appends_the_headers_with_multiple_limits(string policy)
    {
        await using var environment = await ResponseRatelimitingAccessSetup.StartAsync(policy);
        var gateway = environment.Gateway;

        var first = await gateway.GetAsync("test8.test", "/get");
        Assert.Equal(HttpStatusCode.OK, first.Status);
        Assert.Equal(Iterations - 1, first.UpstreamNumber(RemainingImage));
        Assert.Equal(Iterations, first.UpstreamNumber(RemainingVideo));

        var consuming = await gateway.GetAsync("test8.test", ResponseRatelimitingGateway.Limit("video=2, image=1"));
        Assert.Equal(HttpStatusCode.OK, consuming.Status);
        Assert.Equal(Iterations - 1, consuming.UpstreamNumber(RemainingImage));
        Assert.Equal(Iterations, consuming.UpstreamNumber(RemainingVideo));

        await gateway.WaitForRemainingAsync("test8.test", "/response-headers", new Dictionary<string, double> { ["x-ratelimit-remaining-video-second"] = Iterations - 2 });

        var last = await gateway.GetAsync("test8.test", "/get");
        Assert.Equal(HttpStatusCode.OK, last.Status);
        Assert.Equal(Iterations - 2, last.UpstreamNumber(RemainingImage));
        Assert.Equal(Iterations - 2, last.UpstreamNumber(RemainingVideo));
    }

    [Theory(DisplayName = "Plugin: response-ratelimiting (access) Upstream usage headers combines multiple x-woodrun-limit headers from upstream")]
    [MemberData(nameof(Policies))]
    public async Task Combines_multiple_limit_headers_from_upstream(string policy)
    {
        await using var environment = await ResponseRatelimitingAccessSetup.StartAsync(policy);
        var gateway = environment.Gateway;
        const string Both = "/response-headers?x-woodrun-limit=video%3D2&x-woodrun-limit=image%3D1";
        for (var index = 0; index < Iterations; index++)
        {
            Assert.Equal(HttpStatusCode.OK, (await gateway.GetAsync("test4.test", Both)).Status);
        }

        await gateway.GetAsync("test4.test", "/response-headers?x-woodrun-limit=video%3D1");
        await gateway.WaitForRemainingAsync("test4.test", "/response-headers", new Dictionary<string, double> { ["x-ratelimit-remaining-video-second"] = 1 });

        var response = await gateway.GetAsync("test4.test", Both);
        Assert.Equal(HttpStatusCode.TooManyRequests, response.Status);
        Assert.Equal(0, response.Number("x-ratelimit-remaining-image-second"));
        Assert.Equal(0, response.Number("x-ratelimit-remaining-video-second"));
    }
}

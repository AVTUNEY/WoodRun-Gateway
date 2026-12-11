using System.Net;
using static WoodRun.Plugins.Traffic.Tests.BotDetection.BotDetectionConfigs;

namespace WoodRun.Plugins.Traffic.Tests.BotDetection;

public sealed class BotDetectionAccessTests : IAsyncLifetime
{
    private const string PermissionDenied = "7";
    private const string Ok = "0";

    private BotDetectionUpstream? _upstream;
    private BotDetectionGateway? _gateway;

    private BotDetectionGateway Gateway => _gateway!;

    public async ValueTask InitializeAsync()
    {
        _upstream = await BotDetectionUpstream.StartAsync();
        _gateway = await BotDetectionGateway.StartAsync(Gateway(
            _upstream,
            [
                Route("bot.test", Plugin()),
                Route("bot2.test", Plugin($$"""{"deny":["{{HelloWorld}}"]}""")),
                Route("bot3.test", Plugin($$"""{"allow":["{{Facebook}}"]}""")),
            ],
            [
                GrpcRoute("bot-grpc1.test", Plugin()),
                GrpcRoute("bot-grpc2.test", Plugin($$"""{"deny":["{{HelloWorld}}"]}""")),
                GrpcRoute("bot-grpc3.test", Plugin($$"""{"allow":["{{Facebook}}"]}""")),
            ]));
    }

    public async ValueTask DisposeAsync()
    {
        await _gateway!.DisposeAsync();
        await _upstream!.DisposeAsync();
    }

    [Fact(DisplayName = "Plugin: bot-detection (access) allows regular requests")]
    public async Task Allows_regular_requests()
    {
        Assert.Equal(HttpStatusCode.OK, (await Gateway.GetAsync("bot.test")).Status);
        Assert.Equal(HttpStatusCode.OK, (await Gateway.GetAsync("bot.test", Chrome)).Status);
        Assert.Equal(HttpStatusCode.OK, (await Gateway.GetAsync("bot.test", HelloWorld)).Status);
        Assert.Equal(HttpStatusCode.OK, (await Gateway.GetAsync("bot.test", Curl)).Status);
    }

    [Fact(DisplayName = "Plugin: bot-detection (access) allows regular requests #grpc")]
    public async Task Allows_regular_grpc_requests()
    {
        Assert.Equal(Ok, await Gateway.GrpcAsync("bot-grpc1.test"));
        Assert.Equal(Ok, await Gateway.GrpcAsync("bot-grpc1.test", Chrome));
        Assert.Equal(Ok, await Gateway.GrpcAsync("bot-grpc1.test", HelloWorld));
        Assert.Equal(Ok, await Gateway.GrpcAsync("bot-grpc1.test", Curl));
    }

    [Fact(DisplayName = "Plugin: bot-detection (access) blocks bots")]
    public async Task Blocks_bots()
    {
        var googlebot = await Gateway.GetAsync("bot.test", Googlebot);
        var facebook = await Gateway.GetAsync("bot.test", Facebook);

        Assert.Equal(HttpStatusCode.Forbidden, googlebot.Status);
        Assert.Equal(HttpStatusCode.Forbidden, facebook.Status);
        Assert.Contains("\"message\":\"Forbidden\"", googlebot.Body, StringComparison.Ordinal);
    }

    [Fact(DisplayName = "Plugin: bot-detection (access) blocks bots #grpc")]
    public async Task Blocks_grpc_bots()
    {
        Assert.Equal(PermissionDenied, await Gateway.GrpcAsync("bot-grpc1.test", Googlebot));
        Assert.Equal(PermissionDenied, await Gateway.GrpcAsync("bot-grpc1.test", Facebook));
    }

    [Fact(DisplayName = "Plugin: bot-detection (access) blocks denied user-agents")]
    public async Task Blocks_denied_user_agents() =>
        Assert.Equal(HttpStatusCode.Forbidden, (await Gateway.GetAsync("bot2.test", HelloWorld)).Status);

    [Fact(DisplayName = "Plugin: bot-detection (access) blocks denied user-agents #grpc")]
    public async Task Blocks_denied_grpc_user_agents() =>
        Assert.Equal(PermissionDenied, await Gateway.GrpcAsync("bot-grpc2.test", HelloWorld));

    [Fact(DisplayName = "Plugin: bot-detection (access) allows allowed user-agents")]
    public async Task Allows_allowed_user_agents() =>
        Assert.Equal(HttpStatusCode.OK, (await Gateway.GetAsync("bot3.test", Facebook)).Status);

    [Fact(DisplayName = "Plugin: bot-detection (access) allows allowed user-agents #grpc")]
    public async Task Allows_allowed_grpc_user_agents() =>
        Assert.Equal(Ok, await Gateway.GrpcAsync("bot-grpc3.test", Facebook));

    [Fact]
    public async Task Rejects_more_than_one_user_agent_header()
    {
        var response = await Gateway.SendRawAsync("GET /request HTTP/1.1\r\nHost: bot.test\r\nUser-Agent: " + Chrome + "\r\nUser-Agent: " + Curl + "\r\nConnection: close\r\n\r\n");

        Assert.StartsWith("HTTP/1.1 400", response, StringComparison.Ordinal);
        Assert.Contains("\"message\":\"Only one User-Agent header allowed\"", response, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Strips_surrounding_whitespace_before_matching() =>
        Assert.Equal(HttpStatusCode.Forbidden, (await Gateway.GetAsync("bot2.test", "\t" + HelloWorld + " ")).Status);
}

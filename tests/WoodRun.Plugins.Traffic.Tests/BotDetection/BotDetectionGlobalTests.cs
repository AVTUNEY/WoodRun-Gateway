using System.Net;
using static WoodRun.Plugins.Traffic.Tests.BotDetection.BotDetectionConfigs;

namespace WoodRun.Plugins.Traffic.Tests.BotDetection;

public sealed class BotDetectionGlobalTests : IAsyncLifetime
{
    private BotDetectionUpstream? _upstream;
    private BotDetectionGateway? _gateway;

    private BotDetectionGateway Gateway => _gateway!;

    public async ValueTask InitializeAsync()
    {
        _upstream = await BotDetectionUpstream.StartAsync();
        _gateway = await BotDetectionGateway.StartAsync(Gateway(_upstream, ["""{"hosts":["bot.test"]}"""], [], Plugin()));
    }

    public async ValueTask DisposeAsync()
    {
        await _gateway!.DisposeAsync();
        await _upstream!.DisposeAsync();
    }

    [Fact(DisplayName = "Plugin: bot-detection configured global (access) allows regular requests")]
    public async Task Allows_regular_requests()
    {
        Assert.Equal(HttpStatusCode.OK, (await Gateway.GetAsync("bot.test")).Status);
        Assert.Equal(HttpStatusCode.OK, (await Gateway.GetAsync("bot.test", Chrome)).Status);
        Assert.Equal(HttpStatusCode.OK, (await Gateway.GetAsync("bot.test", HelloWorld)).Status);
        Assert.Equal(HttpStatusCode.OK, (await Gateway.GetAsync("bot.test", Curl)).Status);
    }

    [Fact]
    public async Task Blocks_bots_on_every_route() =>
        Assert.Equal(HttpStatusCode.Forbidden, (await Gateway.GetAsync("bot.test", Googlebot)).Status);
}

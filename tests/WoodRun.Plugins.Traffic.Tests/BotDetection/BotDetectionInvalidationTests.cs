using System.Net;
using static WoodRun.Plugins.Traffic.Tests.BotDetection.BotDetectionConfigs;

namespace WoodRun.Plugins.Traffic.Tests.BotDetection;

public sealed class BotDetectionInvalidationTests : IAsyncLifetime
{
    private static readonly TimeSpan _waitLimit = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan _pollInterval = TimeSpan.FromMilliseconds(50);

    private BotDetectionUpstream? _upstream;
    private BotDetectionGateway? _gateway;

    private BotDetectionGateway Gateway => _gateway!;

    public async ValueTask InitializeAsync()
    {
        _upstream = await BotDetectionUpstream.StartAsync();
        _gateway = await BotDetectionGateway.StartAsync(Config("{}"));
    }

    public async ValueTask DisposeAsync()
    {
        await _gateway!.DisposeAsync();
        await _upstream!.DisposeAsync();
    }

    [Fact(DisplayName = "Plugin: bot-detection (hooks) blocks a newly entered user-agent")]
    public async Task Blocks_a_newly_entered_user_agent()
    {
        Assert.Equal(HttpStatusCode.OK, (await Gateway.GetAsync("bot.test", "helloworld")).Status);

        Assert.Equal(HttpStatusCode.Created, await Gateway.ReloadAsync(Config("""{"deny":["helloworld"]}""")));

        Assert.True(await EventuallyAsync("helloworld", HttpStatusCode.Forbidden));
    }

    [Fact(DisplayName = "Plugin: bot-detection (hooks) allows a newly entered user-agent")]
    public async Task Allows_a_newly_entered_user_agent()
    {
        Assert.Equal(HttpStatusCode.Forbidden, (await Gateway.GetAsync("bot.test", Facebook)).Status);

        Assert.Equal(HttpStatusCode.Created, await Gateway.ReloadAsync(Config($$"""{"allow":["{{Facebook}}"]}""")));

        Assert.True(await EventuallyAsync(Facebook, HttpStatusCode.OK));
    }

    private string Config(string pluginConfig) => Gateway(_upstream!, [Route("bot.test", Plugin(pluginConfig))], []);

    private async Task<bool> EventuallyAsync(string userAgent, HttpStatusCode expected)
    {
        var deadline = DateTimeOffset.UtcNow + _waitLimit;
        while (DateTimeOffset.UtcNow < deadline)
        {
            if ((await Gateway.GetAsync("bot.test", userAgent)).Status == expected)
            {
                return true;
            }

            await Task.Delay(_pollInterval, TestContext.Current.CancellationToken);
        }

        return false;
    }
}

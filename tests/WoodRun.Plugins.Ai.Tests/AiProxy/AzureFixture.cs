using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiProxy;

public sealed class AzureFixture : IAsyncLifetime
{
    private FakeOpenAi? _upstream;
    private AiGateway? _gateway;

    internal AiLogFile StatsLog { get; } = new();

    internal FakeOpenAi Upstream => _upstream!;

    internal AiGateway Gateway => _gateway!;

    public async ValueTask InitializeAsync()
    {
        _upstream = await FakeOpenAi.StartAsync(AzureFakeRoutes.ReplyAsync);
        _gateway = await AiGateway.StartAsync(AzureRoutes.Config(_upstream, StatsLog));
    }

    public async ValueTask DisposeAsync()
    {
        if (_gateway is not null)
        {
            await _gateway.DisposeAsync();
        }

        if (_upstream is not null)
        {
            await _upstream.DisposeAsync();
        }

        StatsLog.Dispose();
    }
}

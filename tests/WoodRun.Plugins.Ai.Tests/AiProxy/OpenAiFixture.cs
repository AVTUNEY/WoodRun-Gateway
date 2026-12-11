using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiProxy;

public sealed class OpenAiFixture : IAsyncLifetime
{
    private FakeOpenAi? _upstream;
    private AiGateway? _gateway;

    internal AiLogFile StatsLog { get; } = new();

    internal AiLogFile NoStatsLog { get; } = new();

    internal AiLogFile PayloadsLog { get; } = new();

    internal FakeOpenAi Upstream => _upstream!;

    internal AiGateway Gateway => _gateway!;

    public async ValueTask InitializeAsync()
    {
        _upstream = await FakeOpenAi.StartAsync();
        _gateway = await AiGateway.StartAsync(OpenAiRoutes.Config(_upstream, StatsLog, NoStatsLog, PayloadsLog));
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
        NoStatsLog.Dispose();
        PayloadsLog.Dispose();
    }
}

using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiProxy;

public sealed class GeminiFixture : IAsyncLifetime
{
    private FakeGemini? _upstream;
    private AiGateway? _gateway;

    internal AiLogFile PayloadsLog { get; } = new();

    internal FakeGemini Upstream => _upstream!;

    internal AiGateway Gateway => _gateway!;

    public async ValueTask InitializeAsync()
    {
        _upstream = await FakeGemini.StartAsync();
        _gateway = await AiGateway.StartAsync(GeminiRoutes.Config(_upstream, PayloadsLog));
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

        PayloadsLog.Dispose();
    }
}

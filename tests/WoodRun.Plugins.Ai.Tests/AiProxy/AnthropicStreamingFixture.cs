using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiProxy;

public sealed class AnthropicStreamingFixture : IAsyncLifetime
{
    private FakeAnthropicCohere? _upstream;
    private AiGateway? _gateway;

    internal FakeAnthropicCohere Upstream => _upstream!;

    internal AiGateway Gateway => _gateway!;

    public async ValueTask InitializeAsync()
    {
        _upstream = await FakeAnthropicCohere.StartAnthropicAsync();
        _gateway = await AiGateway.StartAsync(AnthropicRoutes.StreamingConfig(_upstream));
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
    }
}

using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiProxy;

public sealed class CohereStreamingFixture : IAsyncLifetime
{
    private FakeAnthropicCohere? _upstream;
    private AiGateway? _gateway;

    internal FakeAnthropicCohere Upstream => _upstream!;

    internal AiGateway Gateway => _gateway!;

    public async ValueTask InitializeAsync()
    {
        _upstream = await FakeAnthropicCohere.StartCohereAsync();
        _gateway = await AiGateway.StartAsync(CohereRoutes.StreamingConfig(_upstream));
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

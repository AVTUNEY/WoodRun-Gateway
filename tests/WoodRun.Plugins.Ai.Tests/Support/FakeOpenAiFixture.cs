namespace WoodRun.Plugins.Ai.Tests.Support;

public sealed class FakeOpenAiFixture : IAsyncLifetime
{
    private FakeOpenAi? _upstream;

    internal FakeOpenAi Upstream => _upstream!;

    public async ValueTask InitializeAsync() => _upstream = await FakeOpenAi.StartAsync();

    public async ValueTask DisposeAsync()
    {
        if (_upstream is not null)
        {
            await _upstream.DisposeAsync();
        }
    }
}

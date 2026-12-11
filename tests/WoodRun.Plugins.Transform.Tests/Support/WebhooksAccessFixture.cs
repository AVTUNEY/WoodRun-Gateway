namespace WoodRun.Plugins.Transform.Tests.Support;

public sealed class WebhooksAccessFixture : IAsyncLifetime
{
    private WebhooksEchoUpstream? _upstream;
    private WebhooksGateway? _gateway;

    internal WebhooksGateway Gateway => _gateway ?? throw new InvalidOperationException("the gateway is not started");

    public async ValueTask InitializeAsync()
    {
        _upstream = await WebhooksEchoUpstream.StartAsync();
        _gateway = await WebhooksGateway.StartAsync(WebhooksAccessConfig.Build(_upstream.Port));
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

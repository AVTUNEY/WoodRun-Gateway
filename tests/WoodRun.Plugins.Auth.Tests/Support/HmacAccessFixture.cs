namespace WoodRun.Plugins.Auth.Tests.Support;

public sealed class HmacAccessFixture : IAsyncLifetime
{
    private HmacEchoUpstream? _http;
    private HmacEchoUpstream? _grpc;
    private HmacGateway? _gateway;

    internal HmacGateway Gateway => _gateway ?? throw new InvalidOperationException("the gateway is not started");

    public async ValueTask InitializeAsync()
    {
        _http = await HmacEchoUpstream.StartHttpAsync();
        _grpc = await HmacEchoUpstream.StartGrpcAsync();
        _gateway = await HmacGateway.StartAsync(HmacAccessConfig.Build(_http.Port, _grpc.Port));
    }

    public async ValueTask DisposeAsync()
    {
        if (_gateway is not null)
        {
            await _gateway.DisposeAsync();
        }

        if (_grpc is not null)
        {
            await _grpc.DisposeAsync();
        }

        if (_http is not null)
        {
            await _http.DisposeAsync();
        }
    }
}

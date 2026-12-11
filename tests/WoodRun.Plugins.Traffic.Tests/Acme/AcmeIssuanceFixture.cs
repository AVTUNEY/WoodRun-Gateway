namespace WoodRun.Plugins.Traffic.Tests.Acme;

public sealed class AcmeIssuanceFixture : IAsyncLifetime
{
    private AcmeFakeServer? _server;
    private AcmeGateway? _gateway;

    internal AcmeFakeServer Server => _server!;

    internal AcmeGateway Gateway => _gateway!;

    public async ValueTask InitializeAsync()
    {
        _server = await AcmeFakeServer.StartAsync();
        var extra = $$""","preferred_chain":"{{AcmeFakeAuthority.AlternateRootName}}","fail_backoff_minutes":5""";
        _gateway = await AcmeGateway.StartAsync(AcmeDeclarations.Gateway(AcmeDeclarations.Issuing(_server.DirectoryUrl, extra)));
        _gateway.TrustedRoots.AddRange(_server.Authority.Roots);
        _server.Settings.ValidationTarget = _gateway.ProxyHttp;
    }

    public async ValueTask DisposeAsync()
    {
        if (_gateway is not null)
        {
            await _gateway.DisposeAsync();
        }

        if (_server is not null)
        {
            await _server.DisposeAsync();
        }
    }
}

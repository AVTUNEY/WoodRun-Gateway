namespace WoodRun.Plugins.Traffic.Tests.Acme;

internal sealed class AcmeStack : IAsyncDisposable
{
    private AcmeStack(AcmeFakeServer server, AcmeGateway gateway)
    {
        Server = server;
        Gateway = gateway;
    }

    public AcmeFakeServer Server { get; }

    public AcmeGateway Gateway { get; }

    public static async Task<AcmeStack> StartAsync(string extraConfig = "", AcmeFakeSettings? settings = null)
    {
        var server = await AcmeFakeServer.StartAsync(settings);
        var gateway = await AcmeGateway.StartAsync(AcmeDeclarations.Gateway(AcmeDeclarations.Issuing(server.DirectoryUrl, extraConfig)));
        gateway.TrustedRoots.AddRange(server.Authority.Roots);
        server.Settings.ValidationTarget = gateway.ProxyHttp;
        return new AcmeStack(server, gateway);
    }

    public Task<HttpResponseMessage> CreateAsync(string host) => Gateway.AdminPostAsync("/acme", new { host });

    public async ValueTask DisposeAsync()
    {
        await Gateway.DisposeAsync();
        await Server.DisposeAsync();
    }
}

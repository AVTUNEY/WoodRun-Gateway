using WoodRun.Configuration;
using WoodRun.Host.Hosting;

namespace WoodRun.Plugins.Transform.Tests.Support;

internal sealed class GrpcProxy : IAsyncDisposable
{
    private const string ProxyListen = "127.0.0.1:0, 127.0.0.1:0 ssl";

    private readonly string _prefix;

    private GrpcProxy(string prefix, GatewayHost host)
    {
        _prefix = prefix;
        Host = host;
        Http = new HttpClient { BaseAddress = host.ProxyAddresses[0] };
        Https = new HttpClient(TrustingHandler()) { BaseAddress = host.ProxyAddresses[1] };
    }

    public GatewayHost Host { get; }

    public HttpClient Http { get; }

    public HttpClient Https { get; }

    public static async Task<GrpcProxy> StartAsync(string declarativeConfig)
    {
        var prefix = Directory.CreateTempSubdirectory("woodrun-grpc-tests-").FullName;
        var loaded = new WoodRunConfigurationLoader().Load(overrides: new Dictionary<string, ConfigurationValue>
        {
            ["prefix"] = prefix,
            ["database"] = "off",
            ["proxy_listen"] = ProxyListen,
            ["admin_listen"] = "off",
            ["status_listen"] = "off",
            ["stream_listen"] = "off",
            ["declarative_config_string"] = declarativeConfig,
        });
        var configuration = loaded.Configuration ?? throw new InvalidOperationException(loaded.Error);
        var created = GatewayNodeFactory.Create(configuration, GatewayPlugins.Bundled);
        var node = created.Node ?? throw new InvalidOperationException(created.Error);
        return new GrpcProxy(prefix, await GatewayHost.StartAsync(configuration, node, GatewayPlugins.Bundled, TestContext.Current.CancellationToken));
    }

    public async ValueTask DisposeAsync()
    {
        Http.Dispose();
        Https.Dispose();
        await Host.DisposeAsync();
        Directory.Delete(_prefix, recursive: true);
    }

    private static SocketsHttpHandler TrustingHandler() => new()
    {
        SslOptions = { RemoteCertificateValidationCallback = static (_, certificate, _, _) => certificate is not null },
    };
}

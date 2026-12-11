using WoodRun.Configuration;
using WoodRun.Host.Hosting;
using WoodRun.Pdk.Plugins;
using WoodRun.Plugins.Auth.HmacAuth;

namespace WoodRun.Plugins.Auth.Tests.Support;

internal sealed class HmacGateway : IAsyncDisposable
{
    private const string ProxyListen = "127.0.0.1:0, 127.0.0.1:0 http2";

    private readonly string _prefix;

    private HmacGateway(string prefix, GatewayHost host)
    {
        _prefix = prefix;
        Host = host;
        Proxy = new HttpClient { BaseAddress = host.ProxyAddresses[0] };
        Admin = new HttpClient { BaseAddress = host.AdminAddresses[0] };
    }

    public GatewayHost Host { get; }

    public HttpClient Proxy { get; }

    public HttpClient Admin { get; }

    public Uri Grpc => Host.ProxyAddresses[1];

    public static async Task<HmacGateway> StartAsync(string declarativeConfig)
    {
        var prefix = Directory.CreateTempSubdirectory("woodrun-hmac-tests-").FullName;
        var loaded = new WoodRunConfigurationLoader().Load(overrides: new Dictionary<string, ConfigurationValue>
        {
            ["prefix"] = prefix,
            ["database"] = "off",
            ["proxy_listen"] = ProxyListen,
            ["admin_listen"] = "127.0.0.1:0",
            ["status_listen"] = "off",
            ["declarative_config_string"] = declarativeConfig,
            ["stream_listen"] = "off",
        });
        var configuration = loaded.Configuration ?? throw new InvalidOperationException(loaded.Error);
        var clock = new HmacFixedClock(HmacSigner.Now);
        var plugins = new GatewayPlugins(services => Plugins(services, clock));
        var created = GatewayNodeFactory.Create(configuration, plugins);
        var node = created.Node ?? throw new InvalidOperationException(created.Error);
        return new HmacGateway(prefix, await GatewayHost.StartAsync(configuration, node, plugins, TestContext.Current.CancellationToken));
    }

    public async ValueTask DisposeAsync()
    {
        Proxy.Dispose();
        Admin.Dispose();
        await Host.DisposeAsync();
        Directory.Delete(_prefix, recursive: true);
    }

    private static IReadOnlyList<IPluginDefinition> Plugins(PluginServices services, TimeProvider clock) =>
    [
        .. BundledPlugins.Create(services).Select(definition => definition is HmacAuthDefinition ? new HmacClockedDefinition(definition, clock) : definition),
    ];
}

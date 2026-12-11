using WoodRun.Configuration;
using WoodRun.Host.Hosting;
using WoodRun.Pdk.Plugins;
using WoodRun.Plugins.Observability.Datadog;

namespace WoodRun.Plugins.Observability.Tests.Support;

internal sealed class StatsdGateway : IAsyncDisposable
{
    private const string ProxyListen = "127.0.0.1:0, 127.0.0.1:0 http2";
    private const string StreamListen = "127.0.0.1:0";

    private readonly string _prefix;

    private StatsdGateway(string prefix, GatewayHost host)
    {
        _prefix = prefix;
        Host = host;
        Proxy = new HttpClient { BaseAddress = host.ProxyAddresses[0] };
    }

    public GatewayHost Host { get; }

    public HttpClient Proxy { get; }

    public string Hostname => Host.Node.Info.Hostname;

    public Uri Grpc => Host.ProxyAddresses[1];

    public Uri Stream => Host.StreamAddresses.First(static address => address.Scheme == "tcp");

    public static async Task<StatsdGateway> StartAsync(string declarativeConfig, bool withStreams = false, DatadogAgent? datadogAgent = null)
    {
        var prefix = Directory.CreateTempSubdirectory("woodrun-statsd-tests-").FullName;
        var loaded = new WoodRunConfigurationLoader().Load(overrides: new Dictionary<string, ConfigurationValue>
        {
            ["prefix"] = prefix,
            ["database"] = "off",
            ["proxy_listen"] = ProxyListen,
            ["admin_listen"] = "off",
            ["status_listen"] = "off",
            ["declarative_config_string"] = declarativeConfig,
            ["stream_listen"] = withStreams ? StreamListen : "off",
        });
        var configuration = loaded.Configuration ?? throw new InvalidOperationException(loaded.Error);
        var plugins = new GatewayPlugins(services => Plugins(services, datadogAgent));
        var created = GatewayNodeFactory.Create(configuration, plugins);
        var node = created.Node ?? throw new InvalidOperationException(created.Error);
        return new StatsdGateway(prefix, await GatewayHost.StartAsync(configuration, node, plugins, TestContext.Current.CancellationToken));
    }

    public async ValueTask DisposeAsync()
    {
        Proxy.Dispose();
        await Host.DisposeAsync();
        Directory.Delete(_prefix, recursive: true);
    }

    private static IReadOnlyList<IPluginDefinition> Plugins(PluginServices services, DatadogAgent? datadogAgent) => datadogAgent is null
        ? BundledPlugins.Create(services)
        : [.. BundledPlugins.Create(services).Where(static definition => definition is not DatadogDefinition), new DatadogDefinition(datadogAgent)];
}

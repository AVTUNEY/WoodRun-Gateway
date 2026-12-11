using WoodRun.Configuration;
using WoodRun.Host.Hosting;
using WoodRun.Pdk.Plugins;

namespace WoodRun.Plugins.Observability.Tests.Support;

internal sealed class ZipkinGateway : IAsyncDisposable
{
    public const string StreamListen = "127.0.0.1:0";

    private const string ProxyListen = "127.0.0.1:0, 127.0.0.1:0 http2";
    private const string ZipkinName = "zipkin";

    private readonly string _prefix;

    private ZipkinGateway(string prefix, GatewayHost host, ZipkinLogCapture logs)
    {
        _prefix = prefix;
        Host = host;
        Logs = logs;
        Proxy = new HttpClient { BaseAddress = host.ProxyAddresses[0] };
    }

    public GatewayHost Host { get; }

    public ZipkinLogCapture Logs { get; }

    public HttpClient Proxy { get; }

    public Uri Grpc => Host.ProxyAddresses[1];

    public Uri Stream => Host.StreamAddresses[0];

    public static async Task<ZipkinGateway> StartAsync(string declarativeConfig, string streamListen = "off", IReadOnlyDictionary<string, string>? settings = null)
    {
        var prefix = Directory.CreateTempSubdirectory("woodrun-zipkin-tests-").FullName;
        var overrides = new Dictionary<string, ConfigurationValue>
        {
            ["prefix"] = prefix,
            ["database"] = "off",
            ["proxy_listen"] = ProxyListen,
            ["admin_listen"] = "off",
            ["status_listen"] = "off",
            ["declarative_config_string"] = declarativeConfig,
            ["stream_listen"] = streamListen,
        };
        foreach (var (key, value) in settings ?? new Dictionary<string, string>())
        {
            overrides[key] = value;
        }

        var loaded = new WoodRunConfigurationLoader().Load(overrides: overrides);
        var configuration = loaded.Configuration ?? throw new InvalidOperationException(loaded.Error);
        var logs = new ZipkinLogCapture();
        var plugins = new GatewayPlugins(services => Plugins(services, logs));
        var created = GatewayNodeFactory.Create(configuration, plugins);
        var node = created.Node ?? throw new InvalidOperationException(created.Error);
        return new ZipkinGateway(prefix, await GatewayHost.StartAsync(configuration, node, plugins, TestContext.Current.CancellationToken), logs);
    }

    public async ValueTask DisposeAsync()
    {
        Proxy.Dispose();
        await Host.DisposeAsync();
        Logs.Dispose();
        Directory.Delete(_prefix, recursive: true);
    }

    private static IReadOnlyList<IPluginDefinition> Plugins(PluginServices services, ZipkinLogCapture logs) =>
    [
        .. BundledPlugins.Create(services).Where(static definition => definition.Name != ZipkinName),
        new ZipkinCapturingDefinition(logs),
    ];
}

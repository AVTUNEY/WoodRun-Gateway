using WoodRun.Configuration;
using WoodRun.Host.Hosting;
using WoodRun.Pdk.Plugins;
using WoodRun.Plugins.Logging.Syslog;

namespace WoodRun.Plugins.Logging.Tests.Support;

internal sealed class LoggingGateway : IAsyncDisposable
{
    private const string ProxyListen = "127.0.0.1:0, 127.0.0.1:0 ssl http2, 127.0.0.1:0 http2";
    private const string SyslogName = "syslog";

    private readonly string _prefix;

    private LoggingGateway(string prefix, GatewayHost host)
    {
        _prefix = prefix;
        Host = host;
        Proxy = new HttpClient { BaseAddress = host.ProxyAddresses[0] };
        ProxySsl = new HttpClient(TrustingHandler()) { BaseAddress = host.ProxyAddresses[1] };
    }

    public GatewayHost Host { get; }

    public HttpClient Proxy { get; }

    public HttpClient ProxySsl { get; }

    public string Hostname => Host.Node.Info.Hostname;

    public Uri Grpc => Host.ProxyAddresses[2];

    public Uri Grpcs => Host.ProxyAddresses[1];

    public Uri Stream(string scheme) => Host.StreamAddresses.First(address => address.Scheme == scheme);

    public static async Task<LoggingGateway> StartAsync(string declarativeConfig, string streamListen = "off", string? syslogSocket = null)
    {
        var prefix = Directory.CreateTempSubdirectory("woodrun-logging-tests-").FullName;
        var loaded = new WoodRunConfigurationLoader().Load(overrides: new Dictionary<string, ConfigurationValue>
        {
            ["prefix"] = prefix,
            ["database"] = "off",
            ["proxy_listen"] = ProxyListen,
            ["admin_listen"] = "off",
            ["status_listen"] = "off",
            ["declarative_config_string"] = declarativeConfig,
            ["stream_listen"] = streamListen,
        });
        var configuration = loaded.Configuration ?? throw new InvalidOperationException(loaded.Error);
        var plugins = new GatewayPlugins(services => Plugins(services, syslogSocket));
        var created = GatewayNodeFactory.Create(configuration, plugins);
        var node = created.Node ?? throw new InvalidOperationException(created.Error);
        return new LoggingGateway(prefix, await GatewayHost.StartAsync(configuration, node, plugins, TestContext.Current.CancellationToken));
    }

    public static HttpMessageHandler TrustingHandler() => new SocketsHttpHandler
    {
        SslOptions = { RemoteCertificateValidationCallback = static (_, certificate, _, _) => certificate is not null },
    };

    public async ValueTask DisposeAsync()
    {
        Proxy.Dispose();
        ProxySsl.Dispose();
        await Host.DisposeAsync();
        Directory.Delete(_prefix, recursive: true);
    }

    private static IReadOnlyList<IPluginDefinition> Plugins(PluginServices services, string? syslogSocket) =>
    [
        .. BundledPlugins.Create(services).Where(static definition => definition.Name != SyslogName),
        new SyslogDefinition(syslogSocket),
    ];
}

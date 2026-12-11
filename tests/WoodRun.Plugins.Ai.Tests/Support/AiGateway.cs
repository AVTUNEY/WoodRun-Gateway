using WoodRun.Configuration;
using WoodRun.Host.Hosting;
using WoodRun.Pdk.Plugins;

namespace WoodRun.Plugins.Ai.Tests.Support;

internal sealed class AiGateway : IAsyncDisposable
{
    private const string ProxyListen = "127.0.0.1:0, 127.0.0.1:0 ssl http2";

    private readonly string _prefix;

    private AiGateway(string prefix, GatewayHost host)
    {
        _prefix = prefix;
        Host = host;
        Proxy = new HttpClient(new SocketsHttpHandler()) { BaseAddress = host.ProxyAddresses[0] };
    }

    public GatewayHost Host { get; }

    public HttpClient Proxy { get; }

    public Uri ProxySsl => Host.ProxyAddresses[1];

    public static async Task<AiGateway> StartAsync(string declarativeConfig, params IReadOnlyList<IPluginDefinition> extraPlugins)
    {
        var prefix = Directory.CreateTempSubdirectory("woodrun-ai-tests-").FullName;
        var overrides = new Dictionary<string, ConfigurationValue>
        {
            ["prefix"] = prefix,
            ["database"] = "off",
            ["proxy_listen"] = ProxyListen,
            ["admin_listen"] = "off",
            ["status_listen"] = "off",
            ["declarative_config_string"] = declarativeConfig,
        };
        if (extraPlugins.Count > 0)
        {
            overrides["plugins"] = string.Join(',', ["bundled", .. extraPlugins.Select(static plugin => plugin.Name)]);
        }

        var loaded = new WoodRunConfigurationLoader().Load(overrides: overrides);
        var configuration = loaded.Configuration ?? throw new InvalidOperationException(loaded.Error);
        var plugins = new GatewayPlugins(services => [.. BundledPlugins.Create(services), .. extraPlugins]);
        var created = GatewayNodeFactory.Create(configuration, plugins);
        var node = created.Node ?? throw new InvalidOperationException(created.Error);
        return new AiGateway(prefix, await GatewayHost.StartAsync(configuration, node, plugins, TestContext.Current.CancellationToken));
    }

    public async ValueTask DisposeAsync()
    {
        Proxy.Dispose();
        await Host.DisposeAsync();
        Directory.Delete(_prefix, recursive: true);
    }
}

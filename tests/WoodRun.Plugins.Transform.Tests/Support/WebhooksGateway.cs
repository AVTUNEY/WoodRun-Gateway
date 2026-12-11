using WoodRun.Configuration;
using WoodRun.Host.Hosting;
using WoodRun.Pdk.Plugins;
using WoodRun.Plugins.Transform.StandardWebhooks;

namespace WoodRun.Plugins.Transform.Tests.Support;

internal sealed class WebhooksGateway : IAsyncDisposable
{
    private readonly string _prefix;

    private WebhooksGateway(string prefix, GatewayHost host)
    {
        _prefix = prefix;
        Host = host;
        Proxy = new HttpClient { BaseAddress = host.ProxyAddresses[0] };
    }

    public GatewayHost Host { get; }

    public HttpClient Proxy { get; }

    public static async Task<WebhooksGateway> StartAsync(string declarativeConfig)
    {
        var prefix = Directory.CreateTempSubdirectory("woodrun-webhooks-tests-").FullName;
        var loaded = new WoodRunConfigurationLoader().Load(overrides: new Dictionary<string, ConfigurationValue>
        {
            ["prefix"] = prefix,
            ["database"] = "off",
            ["proxy_listen"] = "127.0.0.1:0",
            ["admin_listen"] = "off",
            ["status_listen"] = "off",
            ["declarative_config_string"] = declarativeConfig,
            ["stream_listen"] = "off",
        });
        var configuration = loaded.Configuration ?? throw new InvalidOperationException(loaded.Error);
        var clock = new WebhooksFixedClock(WebhooksSigner.Now);
        var plugins = new GatewayPlugins(services => Plugins(services, clock));
        var created = GatewayNodeFactory.Create(configuration, plugins);
        var node = created.Node ?? throw new InvalidOperationException(created.Error);
        return new WebhooksGateway(prefix, await GatewayHost.StartAsync(configuration, node, plugins, TestContext.Current.CancellationToken));
    }

    public async ValueTask DisposeAsync()
    {
        Proxy.Dispose();
        await Host.DisposeAsync();
        Directory.Delete(_prefix, recursive: true);
    }

    private static IReadOnlyList<IPluginDefinition> Plugins(PluginServices services, TimeProvider clock) =>
    [
        .. BundledPlugins.Create(services).Select(definition => definition is StandardWebhooksDefinition ? new WebhooksClockedDefinition(definition, clock) : definition),
    ];
}

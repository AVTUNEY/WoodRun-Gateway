using WoodRun.Configuration;
using WoodRun.Host.Hosting;
using WoodRun.Pdk.Plugins;
using WoodRun.Plugins.Auth.LdapAuth;

namespace WoodRun.Plugins.Auth.Tests.LdapAuth;

internal sealed class LdapGateway : IAsyncDisposable
{
    private const string ProxyListen = "127.0.0.1:0, 127.0.0.1:0 http2";

    private readonly string _prefix;
    private readonly LdapTimedDefinition _definition;
    private readonly IAsyncDisposable? _owned;

    private LdapGateway(string prefix, GatewayHost host, LdapTimedDefinition definition, IAsyncDisposable? owned)
    {
        _prefix = prefix;
        _definition = definition;
        _owned = owned;
        Host = host;
        Proxy = new HttpClient { BaseAddress = host.ProxyAddresses[0] };
    }

    public GatewayHost Host { get; }

    public HttpClient Proxy { get; }

    public Uri Grpc => Host.ProxyAddresses[1];

    public LdapAuthCache Cache => _definition.Inner.Cache!;

    public static async Task<LdapGateway> StartAsync(string declarativeConfig, TimeProvider time, IAsyncDisposable? owned = null)
    {
        var prefix = Directory.CreateTempSubdirectory("woodrun-ldap-tests-").FullName;
        var loaded = new WoodRunConfigurationLoader().Load(overrides: new Dictionary<string, ConfigurationValue>
        {
            ["prefix"] = prefix,
            ["database"] = "off",
            ["proxy_listen"] = ProxyListen,
            ["admin_listen"] = "off",
            ["status_listen"] = "off",
            ["declarative_config_string"] = declarativeConfig,
        });
        var configuration = loaded.Configuration ?? throw new InvalidOperationException(loaded.Error);
        var definition = new LdapTimedDefinition(time);
        var plugins = new GatewayPlugins(services => Plugins(services, definition));
        var created = GatewayNodeFactory.Create(configuration, plugins);
        var node = created.Node ?? throw new InvalidOperationException(created.Error);
        var host = await GatewayHost.StartAsync(configuration, node, plugins, TestContext.Current.CancellationToken);
        return new LdapGateway(prefix, host, definition, owned);
    }

    public async ValueTask DisposeAsync()
    {
        Proxy.Dispose();
        await Host.DisposeAsync();
        if (_owned is not null)
        {
            await _owned.DisposeAsync();
        }

        Directory.Delete(_prefix, recursive: true);
    }

    private static IReadOnlyList<IPluginDefinition> Plugins(PluginServices services, LdapTimedDefinition definition) =>
    [
        .. BundledPlugins.Create(services).Where(static bundled => bundled.Name != LdapAuthSchema.Name),
        definition,
    ];
}

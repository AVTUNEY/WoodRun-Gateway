using WoodRun.Configuration;
using WoodRun.Host.Hosting;

namespace WoodRun.Host.Tests;

internal sealed class TestGateway : IAsyncDisposable
{
    private TestGateway(string prefix, GatewayHost host)
    {
        Prefix = prefix;
        Host = host;
        Admin = new HttpClient { BaseAddress = host.AdminAddresses[0] };
        Status = new HttpClient { BaseAddress = host.StatusAddresses[0] };
        Proxy = new HttpClient { BaseAddress = host.ProxyAddresses[0] };
    }

    public string Prefix { get; }

    public GatewayHost Host { get; }

    public HttpClient Admin { get; }

    public HttpClient Status { get; }

    public HttpClient Proxy { get; }

    public static async Task<TestGateway> StartAsync(string declarativeConfig = "", string proxyListen = "127.0.0.1:0", GatewayPlugins? plugins = null, string loadedPlugins = "bundled", string streamListen = "off", IReadOnlyDictionary<string, ConfigurationValue>? settings = null)
    {
        plugins ??= GatewayPlugins.Bundled;
        var prefix = Directory.CreateTempSubdirectory("woodrun-host-tests-").FullName;
        var overrides = new Dictionary<string, ConfigurationValue>
        {
            ["prefix"] = prefix,
            ["database"] = "off",
            ["proxy_listen"] = proxyListen,
            ["admin_listen"] = "127.0.0.1:0",
            ["status_listen"] = "127.0.0.1:0",
            ["declarative_config_string"] = declarativeConfig,
            ["plugins"] = loadedPlugins,
            ["stream_listen"] = streamListen,
        };
        foreach (var (name, value) in settings ?? new Dictionary<string, ConfigurationValue>())
        {
            overrides[name] = value;
        }

        var loaded = new WoodRunConfigurationLoader().Load(overrides: overrides);
        var configuration = loaded.Configuration ?? throw new InvalidOperationException(loaded.Error);
        var created = GatewayNodeFactory.Create(configuration, plugins);
        var node = created.Node ?? throw new InvalidOperationException(created.Error);
        return new TestGateway(prefix, await GatewayHost.StartAsync(configuration, node, plugins, TestContext.Current.CancellationToken));
    }

    public async ValueTask DisposeAsync()
    {
        Admin.Dispose();
        Status.Dispose();
        Proxy.Dispose();
        await Host.DisposeAsync();
        Directory.Delete(Prefix, recursive: true);
    }
}

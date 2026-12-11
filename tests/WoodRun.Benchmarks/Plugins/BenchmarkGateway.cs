using WoodRun.Configuration;
using WoodRun.Host.Hosting;

namespace WoodRun.Benchmarks.Plugins;

internal sealed class BenchmarkGateway(string prefix, GatewayHost host) : IAsyncDisposable
{
    public HttpClient Proxy { get; } = new(new SocketsHttpHandler { AllowAutoRedirect = false }) { BaseAddress = host.ProxyAddresses[0] };

    public static async Task<BenchmarkGateway> StartAsync(string declarativeConfig, string tracing = "off")
    {
        var prefix = Directory.CreateTempSubdirectory("woodrun-benchmarks-").FullName;
        var loaded = new WoodRunConfigurationLoader().Load(overrides: new Dictionary<string, ConfigurationValue>
        {
            ["prefix"] = prefix,
            ["database"] = "off",
            ["proxy_listen"] = "127.0.0.1:0",
            ["admin_listen"] = "127.0.0.1:0",
            ["status_listen"] = "off",
            ["declarative_config_string"] = declarativeConfig,
            ["plugins"] = "bundled",
            ["tracing_instrumentations"] = tracing,
        });
        var configuration = loaded.Configuration ?? throw new InvalidOperationException(loaded.Error);
        var plugins = GatewayPlugins.Bundled;
        var created = GatewayNodeFactory.Create(configuration, plugins);
        var node = created.Node ?? throw new InvalidOperationException(created.Error);
        return new BenchmarkGateway(prefix, await GatewayHost.StartAsync(configuration, node, plugins));
    }

    public async ValueTask DisposeAsync()
    {
        Proxy.Dispose();
        await host.DisposeAsync();
        Directory.Delete(prefix, recursive: true);
    }
}

using WoodRun.Configuration;
using WoodRun.Host.Hosting;
using WoodRun.Pdk.Aws;
using WoodRun.Pdk.Plugins;
using WoodRun.Plugins.Serverless.AwsLambda;
using WoodRun.Plugins.Serverless.AzureFunctions;

namespace WoodRun.Plugins.Serverless.Tests.Support;

internal sealed class ServerlessGateway : IAsyncDisposable
{
    private readonly string _prefix;

    private ServerlessGateway(string prefix, GatewayHost host)
    {
        _prefix = prefix;
        Host = host;
        Proxy = new HttpClient(new SocketsHttpHandler { AllowAutoRedirect = false, UseCookies = false }) { BaseAddress = host.ProxyAddresses[0] };
    }

    public GatewayHost Host { get; }

    public HttpClient Proxy { get; }

    public static async Task<ServerlessGateway> StartAsync(string declarativeConfig, ServerlessNetwork network, AwsEnvironment? environment = null)
    {
        var prefix = Directory.CreateTempSubdirectory("woodrun-serverless-tests-").FullName;
        var loaded = new WoodRunConfigurationLoader().Load(overrides: new Dictionary<string, ConfigurationValue>
        {
            ["prefix"] = prefix,
            ["database"] = "off",
            ["proxy_listen"] = "127.0.0.1:0",
            ["admin_listen"] = "off",
            ["status_listen"] = "off",
            ["declarative_config_string"] = declarativeConfig,
        });
        var configuration = loaded.Configuration ?? throw new InvalidOperationException(loaded.Error);
        var plugins = new GatewayPlugins(services => Plugins(services, network, environment ?? ServerlessEnvironments.Empty));
        var created = GatewayNodeFactory.Create(configuration, plugins);
        var node = created.Node ?? throw new InvalidOperationException(created.Error);
        return new ServerlessGateway(prefix, await GatewayHost.StartAsync(configuration, node, plugins, TestContext.Current.CancellationToken));
    }

    public async ValueTask DisposeAsync()
    {
        Proxy.Dispose();
        await Host.DisposeAsync();
        Directory.Delete(_prefix, recursive: true);
    }

    private static IReadOnlyList<IPluginDefinition> Plugins(PluginServices services, ServerlessNetwork network, AwsEnvironment environment) =>
    [
        .. BundledPlugins.Create(services).Where(static definition => definition.Name is not ("aws-lambda" or "azure-functions")),
        new AwsLambdaDefinition(services, environment, network),
        new AzureFunctionsDefinition(network),
    ];
}

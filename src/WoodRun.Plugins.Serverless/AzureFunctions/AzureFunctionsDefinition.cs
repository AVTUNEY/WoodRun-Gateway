using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using WoodRun.Pdk.Plugins;
using WoodRun.Schema.Definitions;

namespace WoodRun.Plugins.Serverless.AzureFunctions;

public sealed class AzureFunctionsDefinition(ServerlessNetwork? network = null) : IPluginDefinition
{
    private const string LogCategory = "WoodRun.Plugins.Serverless.AzureFunctions";
    private const double DefaultKeepaliveMilliseconds = 60000;

    private readonly ConcurrentDictionary<(bool Verify, double Keepalive), HttpMessageInvoker> _invokers = new();

    public string Name => AzureFunctionsSchema.Name;

    public int Priority => 749;

    public SchemaDefinition Schema => AzureFunctionsSchema.Definition;

    public IReadOnlyList<SchemaDefinition> Entities => [];

    public IPluginHandler Create(PluginSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        var config = setup.ReadConfig(ServerlessJsonContext.Default.AzureFunctionsConfig);
        var key = (config.HttpsVerify, config.Keepalive ?? DefaultKeepaliveMilliseconds);
        var invoker = _invokers.GetOrAdd(key, static (settings, connections) => ServerlessHttpHandlers.Create(connections, settings.Verify, settings.Keepalive), network ?? ServerlessNetwork.Default);
        return new AzureFunctionsPlugin(config, invoker, setup.Services, setup.Services.LoggerFactory.CreateLogger(LogCategory));
    }
}

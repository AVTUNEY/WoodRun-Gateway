using WoodRun.Pdk.Plugins;
using WoodRun.Schema.Definitions;

namespace WoodRun.Plugins.Logging.HttpLog;

public sealed class HttpLogDefinition : IPluginDefinition
{
    public string Name => HttpLogSchema.Name;

    public int Priority => 12;

    public SchemaDefinition Schema => HttpLogSchema.Definition;

    public IReadOnlyList<SchemaDefinition> Entities => [];

    public IPluginHandler Create(PluginSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        return new HttpLogPlugin(setup.ReadConfig(LoggingJsonContext.Default.HttpLogConfig), setup.Services.Queues, setup.Services.HttpClient);
    }
}

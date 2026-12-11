using WoodRun.Pdk.Plugins;
using WoodRun.Schema.Definitions;

namespace WoodRun.Plugins.Traffic.RequestSizeLimiting;

public sealed class RequestSizeLimitingDefinition : IPluginDefinition
{
    public string Name => RequestSizeLimitingSchema.Name;

    public int Priority => 951;

    public SchemaDefinition Schema => RequestSizeLimitingSchema.Definition;

    public IReadOnlyList<SchemaDefinition> Entities => [];

    public IPluginHandler Create(PluginSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        return new RequestSizeLimitingPlugin(setup.ReadConfig(TrafficJsonContext.Default.RequestSizeLimitingConfig));
    }
}

using WoodRun.Pdk.Plugins;
using WoodRun.Schema.Definitions;

namespace WoodRun.Plugins.Traffic.Cors;

public sealed class CorsDefinition : IPluginDefinition
{
    public string Name => CorsSchema.Name;

    public int Priority => 2000;

    public SchemaDefinition Schema => CorsSchema.Definition;

    public IReadOnlyList<SchemaDefinition> Entities => [];

    public IPluginHandler Create(PluginSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        return new CorsPlugin(setup.ReadConfig(TrafficJsonContext.Default.CorsConfig));
    }
}

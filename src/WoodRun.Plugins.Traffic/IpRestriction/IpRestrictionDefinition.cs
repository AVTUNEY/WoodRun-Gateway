using WoodRun.Pdk.Plugins;
using WoodRun.Schema.Definitions;

namespace WoodRun.Plugins.Traffic.IpRestriction;

public sealed class IpRestrictionDefinition : IPluginDefinition
{
    public string Name => IpRestrictionSchema.Name;

    public int Priority => 990;

    public SchemaDefinition Schema => IpRestrictionSchema.Definition;

    public IReadOnlyList<SchemaDefinition> Entities => [];

    public IPluginHandler Create(PluginSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        return new IpRestrictionPlugin(setup.ReadConfig(TrafficJsonContext.Default.IpRestrictionConfig));
    }
}

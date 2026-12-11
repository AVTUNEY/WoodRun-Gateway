using WoodRun.Schema.Definitions;

namespace WoodRun.Pdk.Plugins;

public interface IPluginDefinition
{
    string Name { get; }

    int Priority { get; }

    SchemaDefinition Schema { get; }

    IReadOnlyList<SchemaDefinition> Entities { get; }

    IPluginHandler Create(PluginSetup setup);
}

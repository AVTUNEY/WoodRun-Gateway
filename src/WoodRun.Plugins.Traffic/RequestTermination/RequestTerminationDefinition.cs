using WoodRun.Pdk.Plugins;
using WoodRun.Schema.Definitions;

namespace WoodRun.Plugins.Traffic.RequestTermination;

public sealed class RequestTerminationDefinition : IPluginDefinition
{
    public string Name => RequestTerminationSchema.Name;

    public int Priority => 2;

    public SchemaDefinition Schema => RequestTerminationSchema.Definition;

    public IReadOnlyList<SchemaDefinition> Entities => [];

    public IPluginHandler Create(PluginSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        return new RequestTerminationPlugin(setup.ReadConfig(TrafficJsonContext.Default.RequestTerminationConfig), setup.Services);
    }
}

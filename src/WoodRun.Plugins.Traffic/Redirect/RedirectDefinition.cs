using WoodRun.Pdk.Plugins;
using WoodRun.Schema.Definitions;

namespace WoodRun.Plugins.Traffic.Redirect;

public sealed class RedirectDefinition : IPluginDefinition
{
    public string Name => RedirectSchema.Name;

    public int Priority => 779;

    public SchemaDefinition Schema => RedirectSchema.Definition;

    public IReadOnlyList<SchemaDefinition> Entities => [];

    public IPluginHandler Create(PluginSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        return new RedirectPlugin(setup.ReadConfig(TrafficJsonContext.Default.RedirectConfig));
    }
}

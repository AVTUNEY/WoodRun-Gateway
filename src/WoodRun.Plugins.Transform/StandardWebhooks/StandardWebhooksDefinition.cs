using WoodRun.Pdk.Plugins;
using WoodRun.Schema.Definitions;

namespace WoodRun.Plugins.Transform.StandardWebhooks;

public sealed class StandardWebhooksDefinition : IPluginDefinition
{
    public string Name => StandardWebhooksSchema.Name;

    public int Priority => 760;

    public SchemaDefinition Schema => StandardWebhooksSchema.Definition;

    public IReadOnlyList<SchemaDefinition> Entities => [];

    public IPluginHandler Create(PluginSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        return new StandardWebhooksPlugin(setup.ReadConfig(TransformJsonContext.Default.StandardWebhooksConfig), setup.Services.TimeProvider);
    }
}

using WoodRun.Pdk.Plugins;
using WoodRun.Schema.Definitions;

namespace WoodRun.Plugins.Transform.RequestTransformer;

public sealed class RequestTransformerDefinition : IPluginDefinition
{
    public string Name => RequestTransformerSchema.Name;

    public int Priority => 801;

    public SchemaDefinition Schema => RequestTransformerSchema.Definition;

    public IReadOnlyList<SchemaDefinition> Entities => [];

    public IPluginHandler Create(PluginSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        return new RequestTransformerPlugin(setup.ReadConfig(TransformJsonContext.Default.RequestTransformerConfig));
    }
}

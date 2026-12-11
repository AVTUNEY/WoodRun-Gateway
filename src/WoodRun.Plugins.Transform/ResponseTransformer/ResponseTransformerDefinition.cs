using WoodRun.Pdk.Plugins;
using WoodRun.Schema.Definitions;

namespace WoodRun.Plugins.Transform.ResponseTransformer;

public sealed class ResponseTransformerDefinition : IPluginDefinition
{
    public string Name => ResponseTransformerSchema.Name;

    public int Priority => 800;

    public SchemaDefinition Schema => ResponseTransformerSchema.Definition;

    public IReadOnlyList<SchemaDefinition> Entities => [];

    public IPluginHandler Create(PluginSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        return new ResponseTransformerPlugin(setup.ReadConfig(TransformJsonContext.Default.ResponseTransformerConfig));
    }
}

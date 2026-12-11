using WoodRun.Pdk.Plugins;
using WoodRun.Schema.Definitions;

namespace WoodRun.Plugins.Transform.CorrelationId;

public sealed class CorrelationIdDefinition : IPluginDefinition
{
    private CorrelationIdGenerators? _generators;

    public string Name => CorrelationIdSchema.Name;

    public int Priority => 100001;

    public SchemaDefinition Schema => CorrelationIdSchema.Definition;

    public IReadOnlyList<SchemaDefinition> Entities => [];

    public IPluginHandler Create(PluginSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        var generators = LazyInitializer.EnsureInitialized(ref _generators, () => new CorrelationIdGenerators(setup.Services.TimeProvider));
        return new CorrelationIdPlugin(setup.ReadConfig(TransformJsonContext.Default.CorrelationIdConfig), generators);
    }
}

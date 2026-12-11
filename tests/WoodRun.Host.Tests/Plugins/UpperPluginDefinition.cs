using WoodRun.Pdk.Plugins;
using WoodRun.Schema.Definitions;

namespace WoodRun.Host.Tests.Plugins;

internal sealed class UpperPluginDefinition : IPluginDefinition
{
    public string Name => "test-upper";

    public int Priority => 800;

    public SchemaDefinition Schema { get; } = TestPluginSchemas.Create("test-upper");

    public IReadOnlyList<SchemaDefinition> Entities { get; } = [];

    public IPluginHandler Create(PluginSetup setup) => new UpperPlugin();
}

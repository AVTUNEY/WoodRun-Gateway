using WoodRun.Pdk.Plugins;
using WoodRun.Schema.Definitions;

namespace WoodRun.Host.Tests.Plugins;

internal sealed class AuthPluginDefinition : IPluginDefinition
{
    public string Name => "test-auth";

    public int Priority => 1500;

    public SchemaDefinition Schema { get; } = TestPluginSchemas.Create("test-auth");

    public IReadOnlyList<SchemaDefinition> Entities { get; } = [];

    public IPluginHandler Create(PluginSetup setup) => new AuthPlugin();
}

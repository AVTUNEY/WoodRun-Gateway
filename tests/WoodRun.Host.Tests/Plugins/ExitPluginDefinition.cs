using WoodRun.Pdk.Plugins;
using WoodRun.Schema.Definitions;

namespace WoodRun.Host.Tests.Plugins;

internal sealed class ExitPluginDefinition : IPluginDefinition
{
    public string Name => "test-exit";

    public int Priority => 1000;

    public SchemaDefinition Schema { get; } = TestPluginSchemas.Create("test-exit", TestPluginSchemas.Text("mode", "exit"));

    public IReadOnlyList<SchemaDefinition> Entities { get; } = [];

    public IPluginHandler Create(PluginSetup setup) => new ExitPlugin(setup.Instance.Config["mode"]!.GetValue<string>());
}

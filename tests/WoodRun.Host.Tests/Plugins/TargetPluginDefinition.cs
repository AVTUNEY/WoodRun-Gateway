using WoodRun.Pdk.Plugins;
using WoodRun.Schema.Definitions;

namespace WoodRun.Host.Tests.Plugins;

internal sealed class TargetPluginDefinition : IPluginDefinition
{
    public string Name => "test-target";

    public int Priority => 750;

    public SchemaDefinition Schema { get; } = TestPluginSchemas.Create(
        "test-target",
        TestPluginSchemas.Text("scheme", "http"),
        TestPluginSchemas.Text("host", "127.0.0.1"),
        TestPluginSchemas.Text("port", "80"),
        TestPluginSchemas.Text("buffer", "no"));

    public IReadOnlyList<SchemaDefinition> Entities { get; } = [];

    public IPluginHandler Create(PluginSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        return new TargetPlugin(setup.Instance.Config);
    }
}

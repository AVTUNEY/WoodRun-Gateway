using WoodRun.Pdk.Plugins;
using WoodRun.Schema.Definitions;

namespace WoodRun.Host.Tests.Plugins;

internal sealed class RecordingPluginDefinition(string name, int priority, Journal journal) : IPluginDefinition
{
    public string Name { get; } = name;

    public int Priority { get; } = priority;

    public SchemaDefinition Schema { get; } = TestPluginSchemas.Create(name, TestPluginSchemas.Text("tag", "default"));

    public IReadOnlyList<SchemaDefinition> Entities { get; } = [];

    public IPluginHandler Create(PluginSetup setup) =>
        new RecordingPlugin(Name, setup.Instance.Config["tag"]!.GetValue<string>(), journal);
}

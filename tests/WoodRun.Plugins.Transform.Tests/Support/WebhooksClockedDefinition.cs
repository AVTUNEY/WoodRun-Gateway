using WoodRun.Pdk.Plugins;
using WoodRun.Schema.Definitions;

namespace WoodRun.Plugins.Transform.Tests.Support;

internal sealed class WebhooksClockedDefinition(IPluginDefinition inner, TimeProvider clock) : IPluginDefinition
{
    public string Name => inner.Name;

    public int Priority => inner.Priority;

    public SchemaDefinition Schema => inner.Schema;

    public IReadOnlyList<SchemaDefinition> Entities => inner.Entities;

    public IPluginHandler Create(PluginSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        return inner.Create(new PluginSetup(setup.Instance, setup.Snapshot, setup.Services with { TimeProvider = clock }, new SharedPluginData()));
    }
}

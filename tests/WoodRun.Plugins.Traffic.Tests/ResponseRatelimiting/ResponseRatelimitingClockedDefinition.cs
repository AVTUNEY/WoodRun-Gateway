using WoodRun.Core.Counters;
using WoodRun.Pdk.Plugins;
using WoodRun.Schema.Definitions;

namespace WoodRun.Plugins.Traffic.Tests.ResponseRatelimiting;

internal sealed class ResponseRatelimitingClockedDefinition(IPluginDefinition inner, TimeProvider clock, IClusterCounters counters) : IPluginDefinition
{
    public string Name => inner.Name;

    public int Priority => inner.Priority;

    public SchemaDefinition Schema => inner.Schema;

    public IReadOnlyList<SchemaDefinition> Entities => inner.Entities;

    public IPluginHandler Create(PluginSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        var services = setup.Services with { TimeProvider = clock, ResponseClusterCounters = counters };
        return inner.Create(new PluginSetup(setup.Instance, setup.Snapshot, services, new SharedPluginData()));
    }
}

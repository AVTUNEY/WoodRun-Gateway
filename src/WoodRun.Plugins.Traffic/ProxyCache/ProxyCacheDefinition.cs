using WoodRun.Pdk.Plugins;
using WoodRun.Schema.Definitions;

namespace WoodRun.Plugins.Traffic.ProxyCache;

public sealed class ProxyCacheDefinition : IPluginDefinition
{
    private ProxyCacheStore? _store;

    internal ProxyCacheStore? Store => _store;

    public string Name => ProxyCacheSchema.Name;

    public int Priority => 100;

    public SchemaDefinition Schema => ProxyCacheSchema.Definition;

    public IReadOnlyList<SchemaDefinition> Entities => [];

    public IPluginHandler Create(PluginSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        var store = LazyInitializer.EnsureInitialized(ref _store, () => new ProxyCacheStore(setup.Services.TimeProvider));
        return new ProxyCachePlugin(setup.ReadConfig(TrafficJsonContext.Default.ProxyCacheConfig), store, setup.Services.TimeProvider);
    }
}

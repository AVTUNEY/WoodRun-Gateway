using WoodRun.Pdk.Plugins;
using WoodRun.Schema.Definitions;

namespace WoodRun.Plugins.Traffic.RateLimiting;

public sealed class RateLimitingDefinition : IPluginDefinition
{
    private RateLimitingPolicy? _policy;

    public string Name => RateLimitingSchema.Name;

    public int Priority => 910;

    public SchemaDefinition Schema => RateLimitingSchema.Definition;

    public IReadOnlyList<SchemaDefinition> Entities => [];

    public IPluginHandler Create(PluginSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        var services = setup.Services;
        var policy = LazyInitializer.EnsureInitialized(ref _policy, () =>
        {
            var realtime = new RedisCounters(services.Redis);
            return new RateLimitingPolicy(new LocalCounters(services.TimeProvider), realtime, new RedisSyncCounters(realtime, services.Redis, services.TimeProvider), services.ClusterCounters);
        });
        var scope = new RateLimitingScope(setup.Instance.Route?.Id ?? RateLimitingScope.EmptyUuid, setup.Instance.Service?.Id ?? RateLimitingScope.EmptyUuid);
        return new RateLimitingPlugin(setup.ReadConfig(TrafficJsonContext.Default.RateLimitingConfig), policy, scope, services.TimeProvider);
    }
}

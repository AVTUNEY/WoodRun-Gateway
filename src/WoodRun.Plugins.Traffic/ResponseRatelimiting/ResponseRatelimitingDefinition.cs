using Microsoft.Extensions.Logging;
using WoodRun.Pdk.Plugins;
using WoodRun.Plugins.Traffic.RateLimiting;
using WoodRun.Schema.Definitions;

namespace WoodRun.Plugins.Traffic.ResponseRatelimiting;

public sealed class ResponseRatelimitingDefinition : IPluginDefinition
{
    private ResponseRatelimitingPolicy? _policy;

    public string Name => ResponseRatelimitingSchema.Name;

    public int Priority => 900;

    public SchemaDefinition Schema => ResponseRatelimitingSchema.Definition;

    public IReadOnlyList<SchemaDefinition> Entities => [];

    public IPluginHandler Create(PluginSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        var services = setup.Services;
        var logger = services.LoggerFactory.CreateLogger(Name);
        var policy = LazyInitializer.EnsureInitialized(ref _policy, () =>
            new ResponseRatelimitingPolicy(new LocalCounters(services.TimeProvider), new ResponseRatelimitingRedisCounters(services.Redis), services.ResponseClusterCounters, logger));
        var scope = new RateLimitingScope(setup.Instance.Route?.Id ?? RateLimitingScope.EmptyUuid, setup.Instance.Service?.Id ?? RateLimitingScope.EmptyUuid);
        var config = setup.ReadConfig(TrafficJsonContext.Default.ResponseRatelimitingConfig);
        return new ResponseRatelimitingPlugin(config, ResponseRatelimitingLimits.From(config), policy, scope, services.TimeProvider, logger);
    }
}

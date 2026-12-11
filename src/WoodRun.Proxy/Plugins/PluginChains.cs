using System.Collections.Frozen;
using WoodRun.Core.Entities;
using WoodRun.Pdk.Plugins;

namespace WoodRun.Proxy.Plugins;

internal sealed class PluginChains(PluginCombos[] present, PhaseLists globals, FrozenDictionary<string, RoutePlugins> routes, ICertificatePhase[] certificates, AsyncLocal<Pdk.Timing.PluginOperations?>? activeOperations = null)
{
    public static PluginChains Empty { get; } = new([], PhaseLists.Empty, FrozenDictionary<string, RoutePlugins>.Empty, []);

    public ICertificatePhase[] Certificates { get; } = certificates;

    public AsyncLocal<Pdk.Timing.PluginOperations?>? ActiveOperations { get; } = activeOperations;

    public bool IsEmpty => present.Length == 0;

    public bool HasLogPlugins { get; } = present.Any(static combos => combos.HasLogPhase);

    public PhaseLists Globals { get; } = globals;

    public RoutePlugins For(Route route, Service? service) =>
        routes.TryGetValue(route.Id, out var plugins) ? plugins : Build(present, route.Id, service?.Id);

    public static RoutePlugins Build(PluginCombos[] present, string routeId, string? serviceId)
    {
        var entries = new List<PluginEntry>(present.Length);
        var collected = new PhaseListsBuilder();
        foreach (var combos in present)
        {
            var fallback = combos.Lookup(routeId, serviceId, null);
            var byConsumer = combos.Plugin.Scopes.NoConsumer || combos.Consumers.Count == 0
                ? null
                : combos.Consumers.ToFrozenDictionary(static id => id, id => combos.Lookup(routeId, serviceId, id), StringComparer.Ordinal);
            if (fallback is null && byConsumer is null)
            {
                continue;
            }

            entries.Add(new PluginEntry(combos.Plugin.Name, fallback, byConsumer));
            if (fallback is not null)
            {
                collected.Add(combos.Plugin.Name, fallback.Handler, fallback.Id, includeRewrite: false);
            }
        }

        return new RoutePlugins([.. entries], entries.Exists(static entry => entry.ByConsumer is not null), collected.Build());
    }
}

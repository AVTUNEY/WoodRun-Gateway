using System.Collections.Frozen;
using WoodRun.Core.Entities;
using WoodRun.Core.Snapshots;
using WoodRun.Pdk.Plugins;
using WoodRun.Proxy.Plugins;

namespace WoodRun.Proxy.Streams;

internal sealed class StreamPluginChains(StreamPluginStep[] globals, FrozenDictionary<string, StreamPluginStep[]> routes)
{
    public static StreamPluginChains Empty { get; } = new([], FrozenDictionary<string, StreamPluginStep[]>.Empty);

    public StreamPluginStep[] Globals { get; } = globals;

    public StreamPluginStep[] For(Route route) => routes.TryGetValue(route.Id, out var steps) ? steps : [];

    public static StreamPluginChains Build(ConfigSnapshot config, PluginCatalog catalog, PluginServices services)
    {
        ArgumentNullException.ThrowIfNull(config);
        var combos = Collect(config, catalog, services);
        if (combos.Count == 0)
        {
            return Empty;
        }

        PluginCombos[] present = [.. catalog.Plugins.Where(plugin => combos.ContainsKey(plugin.Name)).Select(plugin => combos[plugin.Name])];
        StreamPluginStep[] globals = [.. present.Where(static plugin => plugin.Global is not null).Select(static plugin => Step(plugin.Plugin.Name, plugin.Global!.Handler))];
        var routes = config.Routes.Items.ToFrozenDictionary(
            static route => route.Id,
            route => Steps(present, route.Id, route.Service?.Id),
            StringComparer.Ordinal);
        return new StreamPluginChains(globals, routes);
    }

    private static StreamPluginStep[] Steps(PluginCombos[] present, string routeId, string? serviceId)
    {
        var steps = new List<StreamPluginStep>(present.Length);
        foreach (var combos in present)
        {
            if (combos.Lookup(routeId, serviceId, null) is { } handler)
            {
                steps.Add(Step(combos.Plugin.Name, handler.Handler));
            }
        }

        return [.. steps];
    }

    private static StreamPluginStep Step(string name, IPluginHandler handler) =>
        new(name, handler as IPrereadPhase, handler as IStreamLogPhase);

    private static Dictionary<string, PluginCombos> Collect(ConfigSnapshot config, PluginCatalog catalog, PluginServices services)
    {
        var shared = new SharedPluginData();
        var combos = new Dictionary<string, PluginCombos>(StringComparer.Ordinal);
        foreach (var instance in config.Plugins.Items)
        {
            if (!instance.Enabled || !instance.Protocols.Any(IsStreamSubsystem) || catalog.Find(instance.Name) is not { } plugin)
            {
                continue;
            }

            var handler = plugin.Definition.Create(new PluginSetup(instance, config, services, shared));
            if (handler is not IPrereadPhase and not IStreamLogPhase)
            {
                continue;
            }

            if (!combos.TryGetValue(plugin.Name, out var existing))
            {
                existing = new PluginCombos(plugin);
                combos[plugin.Name] = existing;
            }

            existing.Add(instance.Route?.Id, instance.Service?.Id, instance.Consumer?.Id, handler);
        }

        return combos;
    }

    private static bool IsStreamSubsystem(Protocol protocol) =>
        protocol is Protocol.Tcp or Protocol.Tls or Protocol.Udp or Protocol.TlsPassthrough;
}

using System.Collections.Frozen;
using WoodRun.Core.Entities;
using WoodRun.Core.Snapshots;
using WoodRun.Pdk.Plugins;

namespace WoodRun.Proxy.Plugins;

internal static class PluginChainsBuilder
{
    public static PluginChains Build(ConfigSnapshot config, PluginCatalog catalog, PluginServices services)
    {
        var combos = Collect(config, catalog, services);
        Configure(catalog, combos);
        if (combos.Count == 0)
        {
            return PluginChains.Empty;
        }

        PluginCombos[] present = [.. catalog.Plugins.Where(plugin => combos.ContainsKey(plugin.Name)).Select(plugin => combos[plugin.Name])];
        var globals = new PhaseListsBuilder();
        var certificates = new List<ICertificatePhase>();
        foreach (var plugin in present)
        {
            if (plugin.Global is { } handler)
            {
                globals.Add(plugin.Plugin.Name, handler.Handler, handler.Id, includeRewrite: true);
                if (handler.Handler is ICertificatePhase certificate)
                {
                    certificates.Add(certificate);
                }
            }
        }

        var routes = config.Routes.Items.ToFrozenDictionary(
            static route => route.Id,
            route => PluginChains.Build(present, route.Id, route.Service?.Id),
            StringComparer.Ordinal);
        return new PluginChains(present, globals.Build(), routes, [.. certificates], services.ActiveOperations);
    }

    private static Dictionary<string, PluginCombos> Collect(ConfigSnapshot config, PluginCatalog catalog, PluginServices services)
    {
        var shared = new SharedPluginData();
        var combos = new Dictionary<string, PluginCombos>(StringComparer.Ordinal);
        foreach (var instance in config.Plugins.Items)
        {
            if (!instance.Enabled || !instance.Protocols.Any(IsHttpSubsystem) || catalog.Find(instance.Name) is not { } plugin)
            {
                continue;
            }

            var handler = plugin.Definition.Create(new PluginSetup(instance, config, services, shared));
            if (!combos.TryGetValue(plugin.Name, out var existing))
            {
                existing = new PluginCombos(plugin);
                combos[plugin.Name] = existing;
            }

            existing.Add(instance.Route?.Id, instance.Service?.Id, instance.Consumer?.Id, handler, instance.Id);
        }

        return combos;
    }

    private static void Configure(PluginCatalog catalog, Dictionary<string, PluginCombos> combos)
    {
        foreach (var plugin in catalog.Plugins)
        {
            if (plugin.Definition is IConfigurablePlugin configurable)
            {
                configurable.Configure(combos.TryGetValue(plugin.Name, out var existing) ? existing.Handlers : []);
            }
        }
    }

    private static bool IsHttpSubsystem(Protocol protocol) =>
        protocol is Protocol.Http or Protocol.Https or Protocol.Grpc or Protocol.Grpcs;
}

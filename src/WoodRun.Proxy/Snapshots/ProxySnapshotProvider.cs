using WoodRun.Balancer;
using WoodRun.Balancer.Dns;
using WoodRun.Balancer.Health;
using WoodRun.Core;
using WoodRun.Core.Entities;
using WoodRun.Core.Snapshots;
using WoodRun.Pdk.Plugins;
using WoodRun.Proxy.Pipeline;
using WoodRun.Proxy.Plugins;
using WoodRun.Router.Snapshot;

namespace WoodRun.Proxy.Snapshots;

public sealed class ProxySnapshotProvider
{
    private readonly ConfigSnapshotStore _store;
    private readonly RouterFlavor _flavor;
    private readonly TimeProvider _time;
    private readonly PluginCatalog _plugins;
    private readonly PluginServices _services;
    private readonly HealthStore _health = new();
    private readonly Lock _buildLock = new();
    private ProxySnapshot? _current;

    public ProxySnapshotProvider(ConfigSnapshotStore store, RouterFlavor flavor, DnsClientSettings dns, TimeProvider? time = null, PluginCatalog? plugins = null, PluginServices? services = null)
    {
        ArgumentNullException.ThrowIfNull(store);
        _store = store;
        _flavor = flavor;
        _time = time ?? TimeProvider.System;
        _plugins = plugins ?? PluginCatalog.Empty;
        _services = services ?? PluginServices.Default with { TimeProvider = _time };
        Resolver = new UpstreamResolver(new DnsClient(dns, _time), _time);
    }

    public ProxySnapshot Current
    {
        get
        {
            var config = _store.Current;
            var current = Volatile.Read(ref _current);
            return current is not null && ReferenceEquals(current.Config, config) ? current : Rebuild(config);
        }
    }

    internal UpstreamResolver Resolver { get; }

    public IReadOnlyList<UpstreamHealthReport> UpstreamHealth() => UpstreamHealthReports.For(Current.Balancers);

    public UpstreamHealthViews HealthViews() => new(() => Current.Balancers);

    public static ProxySnapshot Build(ConfigSnapshot config, RouterFlavor flavor, TimeProvider time, HealthStore health) =>
        Build(config, flavor, time, health, PluginCatalog.Empty, PluginServices.Default);

    public static ProxySnapshot Build(ConfigSnapshot config, RouterFlavor flavor, TimeProvider time, HealthStore health, PluginCatalog plugins, PluginServices services)
    {
        ArgumentNullException.ThrowIfNull(config);
        var routes = config.Routes.Items
            .Select(route => (Route: route, Service: route.Service is { } reference ? config.Services.FindById(reference.Id) : null))
            .Where(static pair => pair.Service is not { Enabled: false })
            .ToList();
        var bindings = routes.Select(static pair => new RouteBinding(pair.Route, pair.Service is { } service && IsHttpService(service) ? service : null));
        var streamBindings = routes.Select(static pair => new RouteBinding(pair.Route, pair.Service is { } service && !IsHttpService(service) ? service : null));
        return new ProxySnapshot(config, RouterSnapshot.Build(bindings, flavor), BalancerSet.Build(config, time, health), Tls.SniCertificates.Build(config), Tls.UpstreamTlsMaterial.Build(config))
        {
            Plugins = PluginChainsBuilder.Build(config, plugins, services),
            StreamRouter = StreamRouterSnapshot.Build(streamBindings, flavor),
            StreamPlugins = Streams.StreamPluginChains.Build(config, plugins, services),
        };
    }

    private ProxySnapshot Rebuild(ConfigSnapshot config)
    {
        lock (_buildLock)
        {
            var previous = _current;
            if (previous is not null && ReferenceEquals(previous.Config, config))
            {
                return previous;
            }

            var built = Build(config, _flavor, _time, _health, _plugins, _services);
            built.Balancers.Start(Resolver);
            Volatile.Write(ref _current, built);
            if (previous is not null)
            {
                _ = StopAsync(previous.Balancers);
            }

            return built;
        }
    }

    private static async Task StopAsync(BalancerSet balancers) => await balancers.DisposeAsync();

    private static bool IsHttpService(Service service) =>
        service.Protocol is Protocol.Http or Protocol.Https or Protocol.Grpc or Protocol.Grpcs;
}

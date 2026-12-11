using WoodRun.Balancer;
using WoodRun.Core.Snapshots;
using WoodRun.Proxy.Tls;
using WoodRun.Router.Snapshot;

namespace WoodRun.Proxy.Snapshots;

public sealed record ProxySnapshot(ConfigSnapshot Config, RouterSnapshot Router, BalancerSet Balancers, SniCertificates Certificates, UpstreamTlsMaterial UpstreamTls)
{
    internal Plugins.PluginChains Plugins { get; init; } = WoodRun.Proxy.Plugins.PluginChains.Empty;

    public StreamRouterSnapshot StreamRouter { get; init; } = StreamRouterSnapshot.Empty;

    internal Streams.StreamPluginChains StreamPlugins { get; init; } = WoodRun.Proxy.Streams.StreamPluginChains.Empty;
}

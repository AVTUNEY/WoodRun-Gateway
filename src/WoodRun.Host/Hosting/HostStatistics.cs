using WoodRun.Admin.Node;
using WoodRun.Pdk.Plugins;
using WoodRun.Proxy.Snapshots;

namespace WoodRun.Host.Hosting;

internal sealed class HostStatistics(GatewayNode node) : IGatewayStatistics
{
    public ProxySnapshotProvider? Snapshots { get; set; }

    public IReadOnlyDictionary<string, long> Connections() => node.ConnectionStatistics();

    public IReadOnlyList<UpstreamHealthReport> UpstreamHealth() => Snapshots?.UpstreamHealth() ?? [];
}

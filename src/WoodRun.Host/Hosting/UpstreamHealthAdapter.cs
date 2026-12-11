using System.Globalization;
using System.Text.Json.Nodes;
using WoodRun.Admin.Node;
using WoodRun.Data.Postgres.Events;
using WoodRun.Proxy.Snapshots;

namespace WoodRun.Host.Hosting;

internal sealed class UpstreamHealthAdapter(UpstreamHealthViews views) : IUpstreamHealth
{
    public const string PostHealthChannel = "balancer:post_health";

    private const int PacketParts = 6;

    public JsonObject? Targets(string upstreamId) => views.Targets(upstreamId);

    public JsonObject? Balancer(string upstreamId) => views.Balancer(upstreamId);

    public string? SetHealth(string upstreamId, string hostname, int port, string? ip, bool healthy) =>
        views.SetHealth(upstreamId, hostname, port, ip, healthy);

    public void Apply(ClusterEvent clusterEvent)
    {
        var parts = clusterEvent.Data.Split('|');
        if (clusterEvent.Channel != PostHealthChannel || parts.Length != PacketParts
            || !int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var port))
        {
            return;
        }

        views.SetHealth(parts[4], parts[0], port, parts[1].Length == 0 ? null : parts[1], parts[3] == "1");
    }
}

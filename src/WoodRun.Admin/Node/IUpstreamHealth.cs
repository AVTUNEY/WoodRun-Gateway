using System.Text.Json.Nodes;

namespace WoodRun.Admin.Node;

public interface IUpstreamHealth
{
    JsonObject? Targets(string upstreamId);

    JsonObject? Balancer(string upstreamId);

    string? SetHealth(string upstreamId, string hostname, int port, string? ip, bool healthy);
}

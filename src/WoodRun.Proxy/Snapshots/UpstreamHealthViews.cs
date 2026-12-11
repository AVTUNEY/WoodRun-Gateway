using System.Net.Sockets;
using System.Text.Json.Nodes;
using WoodRun.Balancer;
using WoodRun.Balancer.Health;

namespace WoodRun.Proxy.Snapshots;

public sealed class UpstreamHealthViews(Func<BalancerSet> balancers)
{
    private const string Healthy = "HEALTHY";
    private const string Unhealthy = "UNHEALTHY";
    private const string HealthchecksOff = "HEALTHCHECKS_OFF";

    public JsonObject? Targets(string upstreamId)
    {
        if (Find(upstreamId) is not { } balancer)
        {
            return null;
        }

        var usingChecks = UsesHealthChecks(balancer);
        var targets = new JsonObject();
        foreach (var target in balancer.Targets)
        {
            var status = TargetStatus(balancer, target, address => JsonValue.Create(usingChecks && target.Weight > 0
                ? (address.Available ? Healthy : Unhealthy)
                : HealthchecksOff), "health");
            targets[$"{target.Name}:{target.Port}"] = status;
        }

        return targets;
    }

    public JsonObject? Balancer(string upstreamId)
    {
        if (Find(upstreamId) is not { } balancer)
        {
            return null;
        }

        var hosts = new JsonArray([.. balancer.Targets.Select(target => (JsonNode?)TargetStatus(balancer, target, static address => JsonValue.Create(address.Available), "healthy"))]);
        var (total, unavailable) = Weights(Addresses(balancer, null));
        var healthy = balancer.IsHealthy();
        var balancerHealth = healthy ? Healthy : Unhealthy;
        return new JsonObject
        {
            ["health"] = UsesHealthChecks(balancer) ? balancerHealth : HealthchecksOff,
            ["balancer_health"] = balancerHealth,
            ["id"] = upstreamId,
            ["details"] = new JsonObject { ["healthy"] = healthy, ["weight"] = Weight(total, unavailable), ["hosts"] = hosts },
        };
    }

    public string? SetHealth(string upstreamId, string hostname, int port, string? ip, bool healthy)
    {
        if (Find(upstreamId) is not { } balancer)
        {
            return $"Upstream {upstreamId} has no balancer";
        }

        if (!UsesHealthChecks(balancer))
        {
            return $"no healthchecker found for {balancer.Upstream.Name}";
        }

        foreach (var address in balancer.Addresses.Where(address => address.Target.Name == hostname && address.Port == port && (ip is null || address.IpText == ip)))
        {
            address.Health.Force(healthy ? HealthStatus.Healthy : HealthStatus.Unhealthy);
        }

        return null;
    }

    private UpstreamBalancer? Find(string upstreamId) => balancers().All.FirstOrDefault(balancer => balancer.Upstream.Id == upstreamId);

    private static JsonObject TargetStatus(UpstreamBalancer balancer, BalancerTarget target, Func<BalancerAddress, JsonNode> health, string healthKey)
    {
        var addresses = Addresses(balancer, target);
        var (total, unavailable) = Weights(addresses);
        return new JsonObject
        {
            ["host"] = target.Name,
            ["port"] = target.Port,
            ["dns"] = DnsSource(target, addresses),
            ["nodeWeight"] = target.Weight,
            ["weight"] = Weight(total, unavailable),
            ["addresses"] = new JsonArray([.. addresses.Select(address => (JsonNode?)new JsonObject
            {
                ["ip"] = address.IpText,
                ["port"] = address.Port,
                ["weight"] = address.Weight,
                [healthKey] = health(address),
            })]),
        };
    }

    private static List<BalancerAddress> Addresses(UpstreamBalancer balancer, BalancerTarget? target) =>
        [.. balancer.Addresses.Where(address => target is null || (address.Target.Name == target.Name && address.Target.Port == target.Port))];

    private static (long Total, long Unavailable) Weights(IEnumerable<BalancerAddress> addresses) =>
        addresses.Aggregate((Total: 0L, Unavailable: 0L), static (sum, address) => (sum.Total + address.Weight, sum.Unavailable + (address.Available ? 0 : address.Weight)));

    private static JsonObject Weight(long total, long unavailable) =>
        new() { ["total"] = total, ["unavailable"] = unavailable, ["available"] = total - unavailable };

    private static string DnsSource(BalancerTarget target, List<BalancerAddress> addresses) =>
        addresses.Count == 0 && target.IsName ? "unknown"
        : addresses.FirstOrDefault()?.Ip.AddressFamily == AddressFamily.InterNetworkV6 ? "AAAA"
        : "A";

    private static bool UsesHealthChecks(UpstreamBalancer balancer)
    {
        var checks = balancer.Upstream.Healthchecks;
        return balancer.HasActiveChecks
            || checks.Passive.Unhealthy is { } unhealthy && ((unhealthy.TcpFailures ?? 0) != 0 || (unhealthy.Timeouts ?? 0) != 0 || (unhealthy.HttpFailures ?? 0) != 0);
    }
}

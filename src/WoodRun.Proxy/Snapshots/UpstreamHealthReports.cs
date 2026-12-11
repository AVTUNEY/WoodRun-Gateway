using WoodRun.Balancer;
using WoodRun.Balancer.Health;
using WoodRun.Pdk.Plugins;

namespace WoodRun.Proxy.Snapshots;

internal static class UpstreamHealthReports
{
    public static IReadOnlyList<UpstreamHealthReport> For(BalancerSet balancers)
    {
        var reports = new List<UpstreamHealthReport>();
        foreach (var balancer in balancers.All)
        {
            foreach (var target in balancer.Targets)
            {
                var name = target.Name + ":" + target.Port.ToString(System.Globalization.CultureInfo.InvariantCulture);
                var addresses = balancer.Addresses.Where(address => address.Target.Name == target.Name && address.Target.Port == target.Port).ToList();
                if (addresses.Count == 0)
                {
                    reports.Add(new UpstreamHealthReport(balancer.Upstream.Name, name, null, "dns_error"));
                    continue;
                }

                reports.AddRange(addresses.Select(address => new UpstreamHealthReport(balancer.Upstream.Name, name, address.IpText + ":" + address.Port.ToString(System.Globalization.CultureInfo.InvariantCulture), State(balancer, address))));
            }
        }

        return reports;
    }

    private static string State(UpstreamBalancer balancer, BalancerAddress address) =>
        !balancer.HasHealthChecks ? "healthchecks_off"
        : address.Health.Status is HealthStatus.Healthy or HealthStatus.MostlyHealthy ? "healthy"
        : "unhealthy";
}

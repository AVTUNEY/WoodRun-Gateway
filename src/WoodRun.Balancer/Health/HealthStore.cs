using System.Collections.Concurrent;
using System.Globalization;

namespace WoodRun.Balancer.Health;

public sealed class HealthStore
{
    private readonly ConcurrentDictionary<string, TargetHealth> _targets = new(StringComparer.Ordinal);

    public TargetHealth For(string upstreamId, BalancerAddress address)
    {
        ArgumentNullException.ThrowIfNull(address);
        var key = string.Create(CultureInfo.InvariantCulture, $"{upstreamId}|{address.IpText}|{address.Port}|{address.Target.Name}");
        return _targets.GetOrAdd(key, static _ => new TargetHealth());
    }
}

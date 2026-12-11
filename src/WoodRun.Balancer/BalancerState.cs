using WoodRun.Balancer.Algorithms;

namespace WoodRun.Balancer;

internal sealed record BalancerState(IReadOnlyList<BalancerTarget> Targets, BalancerAddress[] Addresses, IBalancingAlgorithm? Algorithm, DateTimeOffset Expires)
{
    public static BalancerState Unresolved { get; } = new([], [], null, DateTimeOffset.MinValue);

    public string Signature => string.Join(';', Addresses.Select(static address => $"{address.Target.Name}|{address.IpText}|{address.Port}|{address.Weight}"));
}

namespace WoodRun.Balancer;

public sealed record TargetResolution(IReadOnlyList<ResolvedAddress> Addresses, DateTimeOffset Expires);

namespace WoodRun.Balancer;

public sealed class PeerHandle
{
    public static PeerHandle None { get; } = new();

    public int RetryCount { get; set; } = -1;

    public BalancerAddress? Address { get; set; }

    public int? HashIndex { get; set; }

    public HashSet<BalancerAddress> FailedAddresses { get; } = [];
}

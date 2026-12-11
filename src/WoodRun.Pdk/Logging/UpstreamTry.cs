namespace WoodRun.Pdk.Logging;

public sealed record UpstreamTry(string Ip, int Port, long BalancerStart, long BalancerLatency)
{
    public long BalancerStartNanoseconds => BalancerStart * 1_000_000;

    public long BalancerLatencyNanoseconds => BalancerLatency * 1_000_000;

    public string? State { get; init; }

    public int? Code { get; init; }

    public string? Hostname { get; init; }
}

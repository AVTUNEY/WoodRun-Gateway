namespace WoodRun.Balancer.Dns;

public sealed record DnsRecord
{
    public required string Name { get; init; }

    public required DnsRecordType Type { get; init; }

    public required int Ttl { get; init; }

    public string? Address { get; init; }

    public string? Target { get; init; }

    public int Port { get; init; }

    public int Weight { get; init; }

    public int Priority { get; init; }
}

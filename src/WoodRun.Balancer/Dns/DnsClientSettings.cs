using System.Net;

namespace WoodRun.Balancer.Dns;

public sealed record DnsClientSettings
{
    public IReadOnlyList<IPEndPoint> Nameservers { get; init; } = [];

    public IReadOnlyList<string> Search { get; init; } = [];

    public int Ndots { get; init; } = 1;

    public TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(2);

    public int Attempts { get; init; } = 5;

    public IReadOnlyList<DnsRecordType> Order { get; init; } = [DnsRecordType.Last, DnsRecordType.Srv, DnsRecordType.A, DnsRecordType.Cname];

    public IReadOnlyDictionary<string, IReadOnlyList<DnsRecord>> Hosts { get; init; } = new Dictionary<string, IReadOnlyList<DnsRecord>>();

    public double? ValidTtl { get; init; }

    public double StaleTtl { get; init; } = 3600;

    public double NotFoundTtl { get; init; } = 30;

    public double ErrorTtl { get; init; } = 1;
}

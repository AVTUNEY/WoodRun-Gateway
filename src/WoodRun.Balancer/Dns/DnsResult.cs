namespace WoodRun.Balancer.Dns;

public sealed record DnsResult(IReadOnlyList<DnsRecord> Records, int? ErrorCode, string? Error)
{
    public bool IsFound => ErrorCode is null && Records.Count > 0;

    public DateTimeOffset Expires { get; init; } = DateTimeOffset.MaxValue;

    public bool IsExpired(DateTimeOffset now) => now > Expires;

    public static DnsResult Found(IReadOnlyList<DnsRecord> records) => new(records, null, null);

    public static DnsResult Failed(int code, string error) => new([], code, error);
}

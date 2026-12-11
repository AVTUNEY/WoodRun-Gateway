namespace WoodRun.Balancer.Dns;

internal sealed record DnsResponse(ushort Id, bool Truncated, int ResponseCode, IReadOnlyList<DnsRecord> Answers);

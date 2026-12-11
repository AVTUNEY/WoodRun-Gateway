using System.Net;
using WoodRun.Balancer;
using WoodRun.Balancer.Dns;

namespace WoodRun.Proxy.Pipeline;

internal sealed class UpstreamResolver(DnsClient dns, TimeProvider time) : ITargetResolver
{
    public async ValueTask<(IPAddress? Address, int Port, string? Error)> ResolveAsync(string host, int port, CancellationToken cancellationToken, Timing.RequestTiming? timing = null, Pdk.Tracing.Instrumentation.RequestSpans? spans = null)
    {
        if (IPAddress.TryParse(host.Trim('[', ']'), out var literal))
        {
            return (literal, port, null);
        }

        using var span = spans?.Begin("dns_query", "woodrun.dns", 3);
        var result = timing is null ? await dns.ToIpAsync(host, port, cancellationToken) : await ResolveWithTimingAsync(host, port, timing, cancellationToken);
        if (span is not null)
        {
            span.Set("dns.record.domain", host);
            span.Set("dns.record.port", port);
            span.Set("dns.record.ip", result.Address?.ToString());
            span.Error = result.Error;
            span.Failed = result.Address is null;
        }

        return result;
    }

    private async ValueTask<(IPAddress? Address, int Port, string? Error)> ResolveWithTimingAsync(string host, int port, Timing.RequestTiming timing, CancellationToken cancellationToken)
    {
        timing.Enter("dns");
        timing.Enter(host);
        timing.Enter("resolve");
        try
        {
            return await dns.ToIpAsync(host, port, timing.CacheLookup, cancellationToken);
        }
        finally
        {
            timing.Leave();
            timing.Leave();
            timing.Leave();
        }
    }

    public async ValueTask<TargetResolution> ResolveTargetAsync(BalancerTarget target, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(target);
        if (!target.IsName)
        {
            var literal = IPAddress.Parse(target.Name.Trim('[', ']'));
            return new TargetResolution([new ResolvedAddress(literal, target.Name, target.Port, target.Weight)], DateTimeOffset.MaxValue);
        }

        var result = await dns.ResolveAsync(target.Name, null, cancellationToken);
        var expires = result.Expires == DateTimeOffset.MaxValue ? time.GetUtcNow().AddSeconds(1) : result.Expires;
        if (!result.IsFound)
        {
            return new TargetResolution([], expires);
        }

        var addresses = new List<ResolvedAddress>();
        foreach (var record in result.Records)
        {
            if (await AddressOfAsync(record, target, cancellationToken) is { } address)
            {
                addresses.Add(address);
            }
        }

        return new TargetResolution(addresses, expires);
    }

    private async ValueTask<ResolvedAddress?> AddressOfAsync(DnsRecord record, BalancerTarget target, CancellationToken cancellationToken)
    {
        if (record.Type != DnsRecordType.Srv)
        {
            var address = IPAddress.Parse(record.Address!.Trim('[', ']'));
            return new ResolvedAddress(address, record.Address, target.Port, target.Weight);
        }

        var port = record.Port == 0 ? target.Port : record.Port;
        var (ip, resolvedPort, _) = await dns.ToIpAsync(record.Target!, port, cancellationToken);
        return ip is null ? null : new ResolvedAddress(ip, ip.ToString(), resolvedPort, record.Weight == 0 ? 1 : record.Weight);
    }
}

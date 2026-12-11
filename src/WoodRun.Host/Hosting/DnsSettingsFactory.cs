using System.Net;
using WoodRun.Balancer.Dns;
using WoodRun.Configuration;

namespace WoodRun.Host.Hosting;

internal static class DnsSettingsFactory
{
    private const string ResolvConfPath = "/etc/resolv.conf";
    private const string DefaultHostsPath = "/etc/hosts";
    private const int DnsPort = 53;

    public static DnsClientSettings Create(WoodRunConfiguration configuration)
    {
        var dns = configuration.Dns;
        var settings = new DnsClientSettings
        {
            Nameservers = [.. dns.Resolver.Select(Nameserver).OfType<IPEndPoint>()],
            Order = dns.Order.IsEmpty ? new DnsClientSettings().Order : [.. dns.Order.Select(Type).OfType<DnsRecordType>()],
            Hosts = HostsFile.Parse(Read(dns.HostsFile ?? DefaultHostsPath)),
            ValidTtl = dns.ValidTtl,
            StaleTtl = dns.StaleTtl ?? 3600,
            NotFoundTtl = dns.NotFoundTtl ?? 30,
            ErrorTtl = dns.ErrorTtl ?? 1,
        };
        return ResolvConf.Apply(settings, Read(ResolvConfPath));
    }

    private static string Read(string path) => File.Exists(path) ? File.ReadAllText(path) : "";

    private static IPEndPoint? Nameserver(string entry)
    {
        if (IPEndPoint.TryParse(entry, out var endpoint))
        {
            return endpoint.Port == 0 ? new IPEndPoint(endpoint.Address, DnsPort) : endpoint;
        }

        return IPAddress.TryParse(entry, out var address) ? new IPEndPoint(address, DnsPort) : null;
    }

    private static DnsRecordType? Type(string name) => name.ToUpperInvariant() switch
    {
        "LAST" => DnsRecordType.Last,
        "SRV" => DnsRecordType.Srv,
        "A" => DnsRecordType.A,
        "AAAA" => DnsRecordType.Aaaa,
        "CNAME" => DnsRecordType.Cname,
        _ => null,
    };

}

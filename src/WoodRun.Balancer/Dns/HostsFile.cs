using System.Net;
using System.Net.Sockets;

namespace WoodRun.Balancer.Dns;

public static class HostsFile
{
    private const int HostsTtl = 10 * 365 * 24 * 60 * 60;

    public static IReadOnlyDictionary<string, IReadOnlyList<DnsRecord>> Parse(string text)
    {
        var records = new Dictionary<string, List<DnsRecord>>(StringComparer.Ordinal);
        foreach (var raw in (text ?? "").Split('\n'))
        {
            var parts = raw.Split('#')[0].Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 2 || !IPAddress.TryParse(parts[0], out var address))
            {
                continue;
            }

            var type = address.AddressFamily == AddressFamily.InterNetworkV6 ? DnsRecordType.Aaaa : DnsRecordType.A;
            foreach (var name in parts[1..])
            {
                var key = Key(name.ToLowerInvariant(), type);
                if (!records.TryGetValue(key, out var list))
                {
                    list = [];
                    records[key] = list;
                }

                if (list.Count == 0)
                {
                    list.Add(new DnsRecord { Name = name.ToLowerInvariant(), Type = type, Ttl = HostsTtl, Address = address.ToString() });
                }
            }
        }

        return records.ToDictionary(static pair => pair.Key, static pair => (IReadOnlyList<DnsRecord>)pair.Value, StringComparer.Ordinal);
    }

    public static string Key(string name, DnsRecordType type) => (int)type + ":" + name;
}

namespace WoodRun.Balancer.Dns;

internal static class DnsSearch
{
    public static IEnumerable<(string Name, DnsRecordType Type)> Candidates(string name, DnsRecordType? type, DnsClientSettings settings, DnsCache cache)
    {
        var dots = name.Count(static character => character == '.');
        var search = name.EndsWith('.') ? [] : settings.Search;
        var done = new HashSet<DnsRecordType>();
        foreach (var listed in type is { } single ? [single] : settings.Order)
        {
            var current = listed == DnsRecordType.Last ? cache.LastSuccess(name) : listed;
            if (current is not { } resolved || !done.Add(resolved))
            {
                continue;
            }

            var bareFirst = dots >= settings.Ndots || settings.Hosts.ContainsKey(HostsFile.Key(name, resolved));
            if (bareFirst)
            {
                yield return (name, resolved);
            }

            foreach (var domain in search)
            {
                yield return (name + "." + domain, resolved);
            }

            if (!bareFirst)
            {
                yield return (name, resolved);
            }
        }
    }
}

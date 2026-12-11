using System.Globalization;
using System.Net;

namespace WoodRun.Balancer.Dns;

public static class ResolvConf
{
    private const int DnsPort = 53;

    public static DnsClientSettings Apply(DnsClientSettings settings, string text)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var nameservers = new List<IPEndPoint>();
        var search = settings.Search;
        var ndots = settings.Ndots;
        var timeout = settings.Timeout;
        var attempts = settings.Attempts;
        foreach (var raw in (text ?? "").Split('\n'))
        {
            var parts = raw.Split('#', ';')[0].Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries);
            switch (parts)
            {
                case ["nameserver", var address, ..] when IPAddress.TryParse(address, out var ip):
                    nameservers.Add(new IPEndPoint(ip, DnsPort));
                    break;
                case ["search", .. var domains]:
                    search = [.. domains];
                    break;
                case ["domain", var domain, ..]:
                    search = [domain];
                    break;
                case ["options", .. var options]:
                    (ndots, timeout, attempts) = Options(options, ndots, timeout, attempts);
                    break;
            }
        }

        return settings with { Nameservers = settings.Nameservers.Count > 0 ? settings.Nameservers : nameservers, Search = search, Ndots = ndots, Timeout = timeout, Attempts = attempts };
    }

    private static (int Ndots, TimeSpan Timeout, int Attempts) Options(string[] options, int ndots, TimeSpan timeout, int attempts)
    {
        foreach (var option in options)
        {
            var (name, value) = option.Split(':', 2) switch
            {
                [var key, var number] when int.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out var parsed) => (key, parsed),
                _ => (option, -1),
            };
            switch (name)
            {
                case "ndots" when value >= 0:
                    ndots = value;
                    break;
                case "timeout" when value > 0:
                    timeout = TimeSpan.FromSeconds(value);
                    break;
                case "attempts" when value > 0:
                    attempts = value;
                    break;
            }
        }

        return (ndots, timeout, attempts);
    }
}

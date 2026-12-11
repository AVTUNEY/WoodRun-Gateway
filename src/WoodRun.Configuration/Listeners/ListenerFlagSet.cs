using System.Globalization;

namespace WoodRun.Configuration.Listeners;

internal static class ListenerFlagSet
{
    public static Listener Apply(string ip, int port, string normalized, IReadOnlyCollection<string> flags) => new()
    {
        Ip = ip,
        Port = port,
        Normalized = normalized,
        Ssl = flags.Contains(ListenerFlags.Ssl),
        Http2 = flags.Contains(ListenerFlags.Http2),
        ProxyProtocol = flags.Contains(ListenerFlags.ProxyProtocol),
        Deferred = flags.Contains(ListenerFlags.Deferred),
        Bind = flags.Contains(ListenerFlags.Bind),
        ReusePort = flags.Contains(ListenerFlags.ReusePort),
        Udp = flags.Contains(ListenerFlags.Udp),
        Backlog = Backlog(flags),
        Ipv6Only = Ipv6Only(flags),
        SoKeepalive = ValueAfter(flags, ListenerFlags.SoKeepalivePrefix),
    };

    private static int? Backlog(IReadOnlyCollection<string> flags) =>
        int.TryParse(ValueAfter(flags, ListenerFlags.BacklogPrefix), NumberStyles.None, CultureInfo.InvariantCulture, out var backlog)
            ? backlog
            : null;

    private static bool? Ipv6Only(IReadOnlyCollection<string> flags)
    {
        if (flags.Contains(ListenerFlags.Ipv6OnlyOn))
        {
            return true;
        }

        return flags.Contains(ListenerFlags.Ipv6OnlyOff) ? false : null;
    }

    private static string? ValueAfter(IReadOnlyCollection<string> flags, string prefix) =>
        flags.FirstOrDefault(flag => flag.StartsWith(prefix, StringComparison.Ordinal)) is { } flag ? flag[prefix.Length..] : null;
}

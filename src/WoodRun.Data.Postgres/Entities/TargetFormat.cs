using System.Globalization;
using WoodRun.Core.Tools;

namespace WoodRun.Data.Postgres.Entities;

internal static class TargetFormat
{
    public const string InvalidTarget = "Invalid target; not a valid hostname or ip address";

    private const int DefaultPort = 8000;

    public static string? Format(string target)
    {
        var normalized = HostAddresses.Normalize(target);
        if (normalized.Host is not { } host)
        {
            return null;
        }

        var name = host.Type == HostnameType.Ipv6 && !host.Host.Contains('[', StringComparison.Ordinal) ? $"[{host.Host}]" : host.Host;
        return string.Concat(name, ":", (host.Port ?? DefaultPort).ToString(CultureInfo.InvariantCulture));
    }
}

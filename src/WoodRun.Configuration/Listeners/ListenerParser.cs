using System.Collections.Immutable;
using System.Globalization;
using System.Text.RegularExpressions;
using WoodRun.Configuration.Network;
using WoodRun.Configuration.Parsing;

namespace WoodRun.Configuration.Listeners;

internal static partial class ListenerParser
{
    private const string Off = "off";

    public static bool IsOff(ImmutableArray<string> listen) => listen.IsEmpty || LuaWhitespace.Strip(listen[0]) == Off;

    public static string Usage(ImmutableArray<ListenerFlag> flags) =>
        "must be of form: [off] | <ip>:<port> [" + string.Join("] [", flags.Select(static flag => flag.UsageText)) + "], [... next entry ...]";

    public static ImmutableArray<Listener>? Parse(ImmutableArray<string> entries, ImmutableArray<ListenerFlag> flags)
    {
        if (entries.Length == 0)
        {
            return null;
        }

        if (LuaWhitespace.Strip(entries[0]) == Off)
        {
            return [];
        }

        var listeners = ImmutableArray.CreateBuilder<Listener>(entries.Length);
        foreach (var entry in entries)
        {
            var listener = ParseEntry(entry, flags);
            if (listener is null)
            {
                return null;
            }

            listeners.Add(listener);
        }

        return listeners.ToImmutable();
    }

    private static Listener? ParseEntry(string entry, ImmutableArray<ListenerFlag> flags)
    {
        var remainder = " " + entry + " ";
        var found = new List<string>();
        foreach (var flag in flags)
        {
            var match = flag.Extract(ref remainder);
            if (match is not null)
            {
                found.Add(match);
            }
        }

        var endpoint = ParseEndpoint(LuaWhitespace.Strip(remainder));
        if (endpoint is null)
        {
            return null;
        }

        var sanitized = string.Join(' ', found.Where(static flag => flag != ListenerFlags.Http2));
        var normalized = endpoint.Value.Host + ":" + endpoint.Value.Port.ToString(CultureInfo.InvariantCulture)
            + (sanitized.Length == 0 ? string.Empty : " " + sanitized);
        return ListenerFlagSet.Apply(endpoint.Value.Host, endpoint.Value.Port, normalized, found);
    }

    private static (string Host, int Port)? ParseEndpoint(string remainder)
    {
        if (HostAddress.Classify(remainder) == AddressType.Name)
        {
            var match = NameWithPort().Match(remainder);
            return match.Success && int.TryParse(match.Groups["port"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var namePort)
                ? (match.Groups["host"].Value, namePort)
                : null;
        }

        var address = HostAddress.Normalize(remainder);
        if (address?.Port is not { } port)
        {
            return null;
        }

        var host = address.Type == AddressType.Ipv6 ? "[" + address.Host + "]" : address.Host;
        return (host, port);
    }

    [GeneratedRegex(@"^(?<host>.+):(?<port>[0-9]+)$", RegexOptions.Singleline)]
    private static partial Regex NameWithPort();
}

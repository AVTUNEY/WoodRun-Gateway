using System.Text.RegularExpressions;

namespace WoodRun.Core.Tools;

internal static partial class Ipv6Normalizer
{
    private const string InvalidIpv6 = "invalid ipv6 address";
    private const string InvalidIpv6Prefix = "invalid ipv6 address: ";
    private const int Groups = 8;
    private const int GroupWidth = 4;

    public static (string? Host, int? Port, string? Error) Normalize(string address)
    {
        var (check, portText) = SplitBrackets(address);
        int? port = null;
        if (portText is not null)
        {
            var portMatch = BracketPort().Match(portText);
            if (!portMatch.Success || portMatch.Groups[1].Length == 0)
            {
                return (null, null, InvalidIpv6);
            }

            if (!HostAddresses.TryParsePort(portMatch.Groups[1].Value, out var number))
            {
                return (null, null, HostAddresses.InvalidPortNumber);
            }

            port = number;
        }

        var expanded = Expand(check);
        var match = EightGroups().Match(expanded);
        if (!match.Success)
        {
            return (null, null, InvalidIpv6Prefix + address);
        }

        var groups = Enumerable.Range(1, Groups).Select(group => match.Groups[group].Value.PadLeft(GroupWidth, '0'));
        return (string.Join(':', groups).ToLowerInvariant(), port, null);
    }

    private static (string Check, string? Port) SplitBrackets(string address)
    {
        if (!address.StartsWith('['))
        {
            return (address, null);
        }

        var depth = 0;
        for (var position = 0; position < address.Length; position++)
        {
            depth += address[position] switch
            {
                '[' => 1,
                ']' => -1,
                _ => 0,
            };
            if (depth == 0)
            {
                var rest = address[(position + 1)..];
                return (address[1..position], rest.Length == 0 ? null : rest);
            }
        }

        return (address, null);
    }

    private static string Expand(string check)
    {
        if (check.StartsWith(':'))
        {
            check = "0" + check;
        }

        if (check.EndsWith(':'))
        {
            check += "0";
        }

        var compressed = check.IndexOf("::", StringComparison.Ordinal);
        if (compressed < 0)
        {
            return check;
        }

        var colons = check.Count(static character => character == ':');
        var insert = ":" + string.Concat(Enumerable.Repeat("0:", Math.Max(0, Groups - colons)));
        return string.Concat(check.AsSpan(0, compressed), insert, check.AsSpan(compressed + 2));
    }

    [GeneratedRegex(@"^:([0-9]*)\z", RegexOptions.CultureInvariant)]
    private static partial Regex BracketPort();

    [GeneratedRegex(@"^([0-9A-Fa-f]{1,4}):([0-9A-Fa-f]{1,4}):([0-9A-Fa-f]{1,4}):([0-9A-Fa-f]{1,4}):([0-9A-Fa-f]{1,4}):([0-9A-Fa-f]{1,4}):([0-9A-Fa-f]{1,4}):([0-9A-Fa-f]{1,4})\z", RegexOptions.CultureInvariant)]
    private static partial Regex EightGroups();
}

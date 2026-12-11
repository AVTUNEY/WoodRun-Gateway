using System.Globalization;
using System.Text.RegularExpressions;

namespace WoodRun.Configuration.Network;

internal static partial class HostAddress
{
    private const int MaximumPort = 65535;
    private const int MaximumOctet = 255;
    private const int Ipv6Groups = 8;
    private const char Colon = ':';
    private const string DoubleColon = "::";

    public static AddressType Classify(string name)
    {
        if (name.Count(static c => c == Colon) > 1)
        {
            return AddressType.Ipv6;
        }

        return Ipv4Characters().IsMatch(name.Replace(":", string.Empty, StringComparison.Ordinal))
            ? AddressType.Ipv4
            : AddressType.Name;
    }

    public static NormalizedAddress? Normalize(string address)
    {
        var type = Classify(address);
        return type switch
        {
            AddressType.Ipv4 => NormalizeIpv4(address),
            AddressType.Ipv6 => NormalizeIpv6(address),
            _ => CheckHostname(address),
        };
    }

    private static NormalizedAddress? NormalizeIpv4(string address)
    {
        var match = Ipv4WithOptionalPort().Match(address);
        if (!match.Success)
        {
            return null;
        }

        var octets = Enumerable.Range(1, 4).Select(index => int.Parse(match.Groups[index].Value, CultureInfo.InvariantCulture)).ToArray();
        if (octets.Any(static octet => octet > MaximumOctet))
        {
            return null;
        }

        var port = ParsePort(match.Groups["port"]);
        return port == -1 ? null : new NormalizedAddress(AddressType.Ipv4, string.Join('.', octets), port);
    }

    private static NormalizedAddress? NormalizeIpv6(string address)
    {
        var bracketed = BracketedIpv6().Match(address);
        var check = address;
        int? port = null;
        if (bracketed.Success)
        {
            check = bracketed.Groups["address"].Value;
            var parsedPort = ParseBracketedPort(bracketed.Groups["rest"].Value);
            if (parsedPort == -1)
            {
                return null;
            }

            port = parsedPort;
        }

        var expanded = ExpandIpv6(check);
        return expanded is null ? null : new NormalizedAddress(AddressType.Ipv6, expanded, port);
    }

    private static string? ExpandIpv6(string check)
    {
        if (check.StartsWith(Colon))
        {
            check = "0" + check;
        }

        if (check.EndsWith(Colon))
        {
            check += "0";
        }

        var doubleColon = check.IndexOf(DoubleColon, StringComparison.Ordinal);
        if (doubleColon >= 0)
        {
            var colons = check.Count(static c => c == Colon);
            var insert = ":" + string.Concat(Enumerable.Repeat("0:", Math.Max(0, Ipv6Groups - colons)));
            check = string.Concat(check.AsSpan(0, doubleColon), insert, check.AsSpan(doubleColon + DoubleColon.Length));
        }

        var groups = check.Split(Colon);
        if (groups.Length != Ipv6Groups || !groups.All(static group => HexGroup().IsMatch(group)))
        {
            return null;
        }

        return string.Join(Colon, groups.Select(static group => group.PadLeft(4, '0'))).ToLowerInvariant();
    }

    private static NormalizedAddress? CheckHostname(string address)
    {
        var name = address;
        int? port = null;
        var portMatch = TrailingPort().Match(address);
        if (portMatch.Success)
        {
            name = address[..^(portMatch.Groups["port"].Length + 1)];
            port = ParsePort(portMatch.Groups["port"]);
            if (port == -1)
            {
                return null;
            }
        }

        return IsValidHostname(name) ? new NormalizedAddress(AddressType.Name, name, port) : null;
    }

    private static bool IsValidHostname(string name)
    {
        if (!HostnameCharacters().IsMatch(name))
        {
            return false;
        }

        var segments = name.Split('.');
        for (var index = 0; index < segments.Length; index++)
        {
            var segment = segments[index];
            if (segment.EndsWith('-') || (segment.Length == 0 && index != segments.Length - 1))
            {
                return false;
            }
        }

        return true;
    }

    private static int? ParsePort(Group group)
    {
        if (!group.Success || group.Value.Length == 0)
        {
            return null;
        }

        return long.TryParse(group.Value, NumberStyles.None, CultureInfo.InvariantCulture, out var port) && port <= MaximumPort
            ? (int)port
            : -1;
    }

    private static int? ParseBracketedPort(string rest)
    {
        if (rest.Length == 0)
        {
            return null;
        }

        if (rest[0] != Colon || !rest[1..].All(char.IsAsciiDigit))
        {
            return -1;
        }

        return rest.Length == 1 ? -1 : ParsePort(PortOnly().Match(rest).Groups["port"]);
    }

    [GeneratedRegex(@"^[0-9.]+$")]
    private static partial Regex Ipv4Characters();

    [GeneratedRegex(@"^([0-9]{1,3})\.([0-9]{1,3})\.([0-9]{1,3})\.([0-9]{1,3})(?::(?<port>[0-9]+))?$")]
    private static partial Regex Ipv4WithOptionalPort();

    [GeneratedRegex(@"^\[(?<address>[^\]]*)\](?<rest>.*)$", RegexOptions.Singleline)]
    private static partial Regex BracketedIpv6();

    [GeneratedRegex(@"^[0-9a-fA-F]{1,4}$")]
    private static partial Regex HexGroup();

    [GeneratedRegex(@":(?<port>[0-9]+)$")]
    private static partial Regex TrailingPort();

    [GeneratedRegex(@"^:(?<port>[0-9]+)$")]
    private static partial Regex PortOnly();

    [GeneratedRegex(@"^[0-9A-Za-z\-._]+$")]
    private static partial Regex HostnameCharacters();
}

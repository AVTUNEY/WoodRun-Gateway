using System.Globalization;
using System.Text.RegularExpressions;

namespace WoodRun.Core.Tools;

public static partial class HostAddresses
{
    public const string InvalidPortNumber = "invalid port number";

    private const string InvalidIpv4Prefix = "invalid ipv4 address: ";
    private const string InvalidHostnamePrefix = "invalid hostname: ";
    private const int MaxOctet = 255;
    private const int MaxPort = 65535;

    public static HostnameType GetHostnameType(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        if (name.Count(static character => character == ':') > 1)
        {
            return HostnameType.Ipv6;
        }

        return DigitsAndDots().IsMatch(name.Replace(":", "", StringComparison.Ordinal)) ? HostnameType.Ipv4 : HostnameType.Name;
    }

    public static HostNormalization Normalize(string address)
    {
        var type = GetHostnameType(address);
        var (host, port, error) = type switch
        {
            HostnameType.Ipv4 => NormalizeIpv4(address),
            HostnameType.Ipv6 => NormalizeIpv6(address),
            _ => CheckHostname(address),
        };
        return host is null ? HostNormalization.Fail(error!) : HostNormalization.Ok(new NormalizedHost(type, host, port));
    }

    public static (string? Host, int? Port, string? Error) NormalizeIpv4(string address)
    {
        ArgumentNullException.ThrowIfNull(address);
        var match = address.Contains(':', StringComparison.Ordinal) ? Ipv4WithPort().Match(address) : Ipv4().Match(address);
        if (!match.Success)
        {
            return (null, null, InvalidIpv4Prefix + address);
        }

        var octets = Enumerable.Range(1, 4).Select(group => int.Parse(match.Groups[group].Value, CultureInfo.InvariantCulture)).ToList();
        if (octets.Any(static octet => octet > MaxOctet))
        {
            return (null, null, InvalidIpv4Prefix + address);
        }

        var port = match.Groups["port"];
        if (port.Success && !TryParsePort(port.Value, out _))
        {
            return (null, null, InvalidPortNumber);
        }

        var host = string.Join('.', octets.Select(static octet => octet.ToString(CultureInfo.InvariantCulture)));
        return (host, port.Success ? ParsePort(port.Value) : null, null);
    }

    public static (string? Host, int? Port, string? Error) NormalizeIpv6(string address)
    {
        ArgumentNullException.ThrowIfNull(address);
        return Ipv6Normalizer.Normalize(address);
    }

    public static (string? Host, int? Port, string? Error) CheckHostname(string address)
    {
        ArgumentNullException.ThrowIfNull(address);
        var name = address;
        int? port = null;
        var portMatch = TrailingPort().Match(address);
        if (portMatch.Success)
        {
            name = address[..portMatch.Index];
            if (!TryParsePort(portMatch.Groups[1].Value, out var number))
            {
                return (null, null, InvalidPortNumber);
            }

            port = number;
        }

        return IsValidHostname(name) ? (name, port, null) : (null, null, InvalidHostnamePrefix + address);
    }

    internal static bool TryParsePort(string digits, out int port)
    {
        var value = double.Parse(digits, NumberStyles.None, CultureInfo.InvariantCulture);
        port = value > MaxPort ? 0 : (int)value;
        return value <= MaxPort;
    }

    private static int ParsePort(string digits) => TryParsePort(digits, out var port) ? port : 0;

    private static bool IsValidHostname(string name)
    {
        if (!HostnameCharacters().IsMatch(name))
        {
            return false;
        }

        var segments = name.Split('.');
        return !segments.Where((segment, index) => segment.EndsWith('-') || (segment.Length == 0 && index != segments.Length - 1)).Any();
    }

    [GeneratedRegex(@"^[0-9.]+\z", RegexOptions.CultureInvariant)]
    private static partial Regex DigitsAndDots();

    [GeneratedRegex(@"^([0-9]{1,3})\.([0-9]{1,3})\.([0-9]{1,3})\.([0-9]{1,3})\z", RegexOptions.CultureInvariant)]
    private static partial Regex Ipv4();

    [GeneratedRegex(@"^([0-9]{1,3})\.([0-9]{1,3})\.([0-9]{1,3})\.([0-9]{1,3}):(?<port>[0-9]+)\z", RegexOptions.CultureInvariant)]
    private static partial Regex Ipv4WithPort();

    [GeneratedRegex(@":([0-9]+)\z", RegexOptions.CultureInvariant)]
    private static partial Regex TrailingPort();

    [GeneratedRegex(@"^[0-9A-Za-z\-._]+\z", RegexOptions.CultureInvariant)]
    private static partial Regex HostnameCharacters();
}

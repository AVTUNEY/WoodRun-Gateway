using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text.RegularExpressions;

namespace WoodRun.Configuration.Network;

internal static partial class IpRange
{
    private const int Ipv4PrefixLimit = 32;
    private const int Ipv6PrefixLimit = 128;
    private const char PrefixSeparator = '/';

    public static bool IsValidIpOrCidr(string value) =>
        IsValidIpv4(value) || IsValidIpv6(value) || IsValidCidr(value, IsValidIpv4, Ipv4PrefixLimit) || IsValidCidr(value, IsValidIpv6, Ipv6PrefixLimit);

    private static bool IsValidCidr(string value, Func<string, bool> isValidAddress, int prefixLimit)
    {
        var separator = value.IndexOf(PrefixSeparator, StringComparison.Ordinal);
        if (separator < 0)
        {
            return false;
        }

        var prefix = value[(separator + 1)..];
        return IsCanonicalPrefix(prefix, prefixLimit) && isValidAddress(value[..separator]);
    }

    private static bool IsCanonicalPrefix(string prefix, int limit) =>
        int.TryParse(prefix, NumberStyles.None, CultureInfo.InvariantCulture, out var length)
        && length <= limit
        && length.ToString(CultureInfo.InvariantCulture) == prefix;

    private static bool IsValidIpv4(string value) => StrictIpv4().IsMatch(value);

    private static bool IsValidIpv6(string value) =>
        value.Contains(':', StringComparison.Ordinal)
        && value.IndexOfAny(['[', ']', '%', '/']) < 0
        && IPAddress.TryParse(value, out var address)
        && address.AddressFamily == AddressFamily.InterNetworkV6;

    [GeneratedRegex(@"^(25[0-5]|2[0-4][0-9]|1[0-9][0-9]|[1-9]?[0-9])(\.(25[0-5]|2[0-4][0-9]|1[0-9][0-9]|[1-9]?[0-9])){3}$")]
    private static partial Regex StrictIpv4();
}

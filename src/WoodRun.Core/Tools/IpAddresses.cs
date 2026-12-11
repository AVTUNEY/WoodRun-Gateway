using System.Globalization;

namespace WoodRun.Core.Tools;

public static class IpAddresses
{
    private const int MaxIpv4Prefix = 32;
    private const int MaxIpv6Prefix = 128;

    public static bool IsValidIpv4(string? text) => text is not null && InetAddressText.IsIpv4(text);

    public static bool IsValidIpv6(string? text) => text is not null && InetAddressText.IsIpv6(text);

    public static bool IsValidIp(string? text) => IsValidIpv4(text) || IsValidIpv6(text);

    public static bool IsValidCidrV4(string? text) => IsCidr(text, MaxIpv4Prefix, IsValidIpv4);

    public static bool IsValidCidrV6(string? text) => IsCidr(text, MaxIpv6Prefix, IsValidIpv6);

    public static bool IsValidCidr(string? text) => IsValidCidrV4(text) || IsValidCidrV6(text);

    public static bool IsValidIpOrCidrV4(string? text) => IsValidIpv4(text) || IsValidCidrV4(text);

    public static bool IsValidIpOrCidrV6(string? text) => IsValidIpv6(text) || IsValidCidrV6(text);

    public static bool IsValidIpOrCidr(string? text) => IsValidIp(text) || IsValidCidr(text);

    private static bool IsCidr(string? text, int maxPrefix, Func<string, bool> isAddress)
    {
        if (string.IsNullOrEmpty(text))
        {
            return false;
        }

        var slash = text.IndexOf('/', StringComparison.Ordinal);
        if (slash < 0)
        {
            return false;
        }

        var prefix = text[(slash + 1)..];
        return IsCanonicalPrefix(prefix, maxPrefix) && isAddress(text[..slash]);
    }

    private static bool IsCanonicalPrefix(string prefix, int maxPrefix) =>
        int.TryParse(prefix, NumberStyles.None, CultureInfo.InvariantCulture, out var value)
        && value <= maxPrefix
        && value.ToString(CultureInfo.InvariantCulture) == prefix;
}

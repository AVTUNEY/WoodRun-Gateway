using WoodRun.Core.Tools;

namespace WoodRun.Schema.Typedefs;

internal static class HostValidators
{
    public const string MustNotHavePort = "must not have a port";
    public const string MustNotBeIp = "must not be an IP";
    public const string WildcardPlacement = "wildcard must be leftmost or rightmost character";
    public const string OneWildcardOnly = "only one wildcard must be specified";

    private const string InvalidValuePrefix = "invalid value: ";
    private const string NotAnIpPrefix = "not an ip address: ";
    private const string InvalidIpOrCidrPrefix = "invalid ip or cidr range: '";
    private const string InvalidIpv4CidrPrefix = "invalid ipv4 cidr range: '";
    private const string QuoteSuffix = "'";
    private const string WildcardStandIn = "wildcard";
    private const string HostWildcardStandIn = "abc";
    private const char WildcardCharacter = '*';

    public static string? FindHostError(string host)
    {
        var result = HostAddresses.Normalize(host);
        if (result.Error is not null and not HostAddresses.InvalidPortNumber)
        {
            return InvalidValuePrefix + host;
        }

        return result.Error is not null || result.Host!.Port is not null ? MustNotHavePort : null;
    }

    public static string? FindHostWithOptionalPortError(string host) => HostAddresses.Normalize(host).Error;

    public static string? FindIpError(string ip) => IpAddresses.IsValidIp(ip) ? null : NotAnIpPrefix + ip;

    public static string? FindIpOrCidrError(string text) =>
        IpAddresses.IsValidIpOrCidr(text) ? null : InvalidIpOrCidrPrefix + text + QuoteSuffix;

    public static string? FindIpOrCidrV4Error(string text) =>
        IpAddresses.IsValidIpOrCidrV4(text) ? null : InvalidIpv4CidrPrefix + text + QuoteSuffix;

    public static string? FindSniError(string host)
    {
        var result = HostAddresses.Normalize(host);
        if (result.Error is not null and not HostAddresses.InvalidPortNumber)
        {
            return InvalidValuePrefix + host;
        }

        if (result.Host is { Type: not HostnameType.Name })
        {
            return MustNotBeIp;
        }

        return result.Error is not null || result.Host!.Port is not null ? MustNotHavePort : null;
    }

    public static string? FindWildcardHostError(string host)
    {
        var position = host.IndexOf(WildcardCharacter, StringComparison.Ordinal);
        if (position < 0)
        {
            return FindSniError(host);
        }

        if (position != 0 && position != host.Length - 1)
        {
            return WildcardPlacement;
        }

        if (host.Count(static character => character == WildcardCharacter) > 1)
        {
            return OneWildcardOnly;
        }

        return FindSniError(host.Replace("*", WildcardStandIn, StringComparison.Ordinal));
    }

    public static string? FindHostWithWildcardsError(string host) =>
        FindHostWithOptionalPortError(host.Replace("*", HostWildcardStandIn, StringComparison.Ordinal));
}

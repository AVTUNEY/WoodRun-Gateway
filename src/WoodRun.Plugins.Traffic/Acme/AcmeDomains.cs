using System.Collections.Frozen;

namespace WoodRun.Plugins.Traffic.Acme;

internal sealed class AcmeDomains
{
    private const char Wildcard = '*';

    private readonly FrozenSet<string> _plain;
    private readonly string[] _suffixes;
    private readonly bool _configured;

    private AcmeDomains(FrozenSet<string> plain, string[] suffixes, bool configured)
    {
        _plain = plain;
        _suffixes = suffixes;
        _configured = configured;
    }

    public static AcmeDomains Build(IReadOnlyList<string>? domains)
    {
        if (domains is null)
        {
            return new AcmeDomains([], [], configured: false);
        }

        var plain = domains.Where(static domain => !domain.StartsWith(Wildcard)).ToFrozenSet(StringComparer.Ordinal);
        var suffixes = domains.Where(static domain => domain.StartsWith(Wildcard)).Select(static domain => domain[1..]).ToArray();
        return new AcmeDomains(plain, suffixes, configured: true);
    }

    public bool Matches(string host)
    {
        if (!_configured)
        {
            return false;
        }

        if (_plain.Contains(host))
        {
            return true;
        }

        foreach (var suffix in _suffixes)
        {
            if (host.EndsWith(suffix, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    public bool Allows(AcmeConfig config, string host)
    {
        if (!config.EnableIpv4CommonName && IsIpv4(host))
        {
            return false;
        }

        return config.AllowAnyDomain || Matches(host);
    }

    private static bool IsIpv4(string host)
    {
        var groups = 0;
        var digits = 0;
        foreach (var character in host)
        {
            if (char.IsAsciiDigit(character))
            {
                digits++;
                continue;
            }

            if (character != '.' || digits == 0)
            {
                return false;
            }

            groups++;
            digits = 0;
        }

        return groups == 3 && digits > 0;
    }
}

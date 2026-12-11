using System.Text.RegularExpressions;

namespace WoodRun.Plugins.Traffic.Cors;

internal static partial class OriginUrl
{
    public static NormalizedOrigin Normalize(string origin)
    {
        var rest = Fragment().Replace(origin, "", 1);
        string? scheme = null;
        var schemeMatch = Scheme().Match(rest);
        if (schemeMatch.Success)
        {
            scheme = schemeMatch.Groups[1].Value;
            rest = rest[schemeMatch.Length..];
        }

        var authorityMatch = Authority().Match(rest);
        if (!authorityMatch.Success)
        {
            return new NormalizedOrigin(origin, origin);
        }

        var authority = UserInfo().Replace(authorityMatch.Groups[1].Value, "", 1);
        string? port = null;
        var portMatch = Port().Match(authority);
        if (portMatch.Success)
        {
            port = portMatch.Groups[1].Value;
            authority = authority[..portMatch.Index];
        }

        if (authority.Length == 0)
        {
            return new NormalizedOrigin(origin, origin);
        }

        var host = Bracketed().Match(authority) is { Success: true } bracketed ? bracketed.Groups[1].Value : authority;
        if ((scheme == "http" && port == "80") || (scheme == "https" && port == "443"))
        {
            port = null;
        }

        var domain = (scheme is null ? "" : scheme + "://") + host + (port is null ? "" : ":" + port);
        return new NormalizedOrigin(domain, host);
    }

    [GeneratedRegex("#.*\\z", RegexOptions.Singleline | RegexOptions.CultureInvariant)]
    private static partial Regex Fragment();

    [GeneratedRegex(@"^([A-Za-z0-9][A-Za-z0-9+\-.]*):", RegexOptions.CultureInvariant)]
    private static partial Regex Scheme();

    [GeneratedRegex("^//([^/]*)", RegexOptions.CultureInvariant)]
    private static partial Regex Authority();

    [GeneratedRegex("^[^@]*@", RegexOptions.CultureInvariant)]
    private static partial Regex UserInfo();

    [GeneratedRegex(@":([^:\]]*)\z", RegexOptions.CultureInvariant)]
    private static partial Regex Port();

    [GeneratedRegex(@"^\[(.+)\]\z", RegexOptions.Singleline | RegexOptions.CultureInvariant)]
    private static partial Regex Bracketed();
}

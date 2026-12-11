using System.Text.RegularExpressions;

namespace WoodRun.Core.Tools;

public static partial class SocketUrl
{
    public const string InvalidUrl = "invalid url";

    public static ParsedUrl? Parse(string url)
    {
        ArgumentNullException.ThrowIfNull(url);
        if (url.Length == 0)
        {
            return null;
        }

        var rest = url;
        var fragment = Take(Fragment(), ref rest);
        var scheme = Take(Scheme(), ref rest);
        var authority = Take(Authority(), ref rest);
        var query = Take(Query(), ref rest);
        var parameters = Take(Parameters(), ref rest);
        var parsed = new ParsedUrl
        {
            Scheme = scheme,
            Authority = authority,
            Fragment = fragment,
            Query = query,
            Parameters = parameters,
            Path = rest.Length == 0 ? null : rest,
        };

        return authority is null ? parsed : WithHostAndPort(parsed, authority);
    }

    private static ParsedUrl WithHostAndPort(ParsedUrl parsed, string authority)
    {
        var hostAndPort = authority;
        var userInfo = Take(UserInfo(), ref hostAndPort);
        var port = Take(Port(), ref hostAndPort);
        string? host = null;
        if (hostAndPort.Length > 0)
        {
            var bracketed = BracketedHost().Match(hostAndPort);
            host = bracketed.Success ? bracketed.Groups[1].Value : hostAndPort;
        }

        return parsed with { UserInfo = userInfo, Host = host, Port = port };
    }

    private static string? Take(Regex pattern, ref string text)
    {
        var match = pattern.Match(text);
        if (!match.Success)
        {
            return null;
        }

        text = string.Concat(text.AsSpan(0, match.Index), text.AsSpan(match.Index + match.Length));
        return match.Groups[1].Value;
    }

    [GeneratedRegex(@"#(.*)\z", RegexOptions.Singleline | RegexOptions.CultureInvariant)]
    private static partial Regex Fragment();

    [GeneratedRegex(@"^([A-Za-z0-9][A-Za-z0-9+\-.]*):", RegexOptions.CultureInvariant)]
    private static partial Regex Scheme();

    [GeneratedRegex("^//([^/]*)", RegexOptions.CultureInvariant)]
    private static partial Regex Authority();

    [GeneratedRegex(@"\?(.*)", RegexOptions.Singleline | RegexOptions.CultureInvariant)]
    private static partial Regex Query();

    [GeneratedRegex(";(.*)", RegexOptions.Singleline | RegexOptions.CultureInvariant)]
    private static partial Regex Parameters();

    [GeneratedRegex("^([^@]*)@", RegexOptions.CultureInvariant)]
    private static partial Regex UserInfo();

    [GeneratedRegex(@":([^:\]]*)\z", RegexOptions.CultureInvariant)]
    private static partial Regex Port();

    [GeneratedRegex(@"^\[(.+)\]\z", RegexOptions.Singleline | RegexOptions.CultureInvariant)]
    private static partial Regex BracketedHost();
}

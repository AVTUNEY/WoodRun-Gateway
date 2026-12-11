using System.Text;
using System.Text.Json.Nodes;
using WoodRun.Core.Tools;

namespace WoodRun.Plugins.Auth.OAuth2;

internal static class OAuth2RedirectUri
{
    public static string Build(ParsedUrl parsed, JsonObject response, bool inFragment)
    {
        var arguments = OAuth2QueryText.Decode(inFragment ? parsed.Fragment : parsed.Query);
        foreach (var (name, value) in response)
        {
            arguments[name] = value?.DeepClone();
        }

        var encoded = OAuth2QueryText.Encode(arguments);
        return Compose(inFragment ? parsed with { Fragment = encoded } : parsed with { Query = encoded });
    }

    private static string Compose(ParsedUrl parsed)
    {
        var url = new StringBuilder(parsed.Path ?? "");
        if (parsed.Parameters is not null)
        {
            url.Append(';').Append(parsed.Parameters);
        }

        if (parsed.Query is not null)
        {
            url.Append('?').Append(parsed.Query);
        }

        if (Authority(parsed) is { } authority)
        {
            url.Insert(0, "//" + authority);
        }

        if (parsed.Scheme is not null)
        {
            url.Insert(0, parsed.Scheme + ":");
        }

        if (parsed.Fragment is not null)
        {
            url.Append('#').Append(parsed.Fragment);
        }

        return url.ToString();
    }

    private static string? Authority(ParsedUrl parsed)
    {
        if (parsed.Host is not { } host)
        {
            return parsed.Authority;
        }

        var authority = host.Contains(':', StringComparison.Ordinal) ? "[" + host + "]" : host;
        if (parsed.Port is not null)
        {
            authority += ":" + parsed.Port;
        }

        return parsed.UserInfo is { } userInfo ? userInfo + "@" + authority : authority;
    }
}

using System.Text.RegularExpressions;
using WoodRun.Pdk.Context;

namespace WoodRun.Plugins.Auth.Jwt;

internal static partial class JwtTokens
{
    public static IReadOnlyList<string?> Find(PluginContext context, JwtConfig config)
    {
        var tokens = new List<string?>();
        var query = context.Request.GetQuery();
        foreach (var name in config.UriParamNames)
        {
            foreach (var value in query.Get(name).Values)
            {
                if (value != "")
                {
                    AddUnique(tokens, value);
                }
            }
        }

        foreach (var name in config.CookieNames)
        {
            if (Cookie(context, name) is { Length: > 0 } cookie)
            {
                AddUnique(tokens, cookie);
            }
        }

        foreach (var name in config.HeaderNames)
        {
            if (context.Request.GetHeader(name) is { } header && Bearer().Match(header) is { Success: true } match && match.Groups[1].Value != "")
            {
                AddUnique(tokens, match.Groups[1].Value);
            }
        }

        return tokens;
    }

    private static void AddUnique(List<string?> tokens, string? token)
    {
        if (!tokens.Contains(token))
        {
            tokens.Add(token);
        }
    }

    private static string? Cookie(PluginContext context, string name)
    {
        foreach (var header in context.Request.GetHeaderValues("Cookie"))
        {
            foreach (var pair in (header ?? "").Split(';'))
            {
                var equals = pair.IndexOf('=', StringComparison.Ordinal);
                if (equals > 0 && string.Equals(pair[..equals].Trim(), name, StringComparison.OrdinalIgnoreCase))
                {
                    return pair[(equals + 1)..].Trim();
                }
            }
        }

        return null;
    }

    [GeneratedRegex(@"\s*[Bb]earer\s+(.+)", RegexOptions.CultureInvariant)]
    private static partial Regex Bearer();
}

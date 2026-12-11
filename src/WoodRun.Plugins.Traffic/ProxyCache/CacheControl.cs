using System.Globalization;
using System.Text.RegularExpressions;

namespace WoodRun.Plugins.Traffic.ProxyCache;

internal static partial class CacheControl
{
    public static Dictionary<string, object> Parse(string? header)
    {
        var directives = new Dictionary<string, object>(StringComparer.Ordinal);
        foreach (var part in (header ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            if (Directive().Match(part) is not { Success: true } match)
            {
                continue;
            }

            var value = match.Groups[2].Success ? match.Groups[2].Value : null;
            directives[match.Groups[1].Value.ToLowerInvariant()] = value is null ? true
                : double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) ? number : value;
        }

        return directives;
    }

    public static bool Has(Dictionary<string, object> directives, string name) => directives.ContainsKey(name);

    public static double? Number(Dictionary<string, object> directives, string name) =>
        directives.TryGetValue(name, out var value) && value is double number ? number : null;

    public static double ResourceTtl(Dictionary<string, object> directives, string? expires, long now)
    {
        var maxAge = Number(directives, "s-maxage") ?? Number(directives, "max-age");
        if (maxAge is null && expires is not null && DateTimeOffset.TryParseExact(expires, "r", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var expiry))
        {
            maxAge = expiry.ToUnixTimeSeconds() - now;
        }

        return maxAge is { } age ? Math.Max(age, 0) : 0;
    }

    [GeneratedRegex(@"^\s*([^=]+)(?:=(.+))?", RegexOptions.CultureInvariant)]
    private static partial Regex Directive();
}

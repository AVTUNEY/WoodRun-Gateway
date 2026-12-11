using System.Text.RegularExpressions;

namespace WoodRun.Plugins.Transform.ResponseTransformer;

internal static partial class JsonMediaType
{
    public static bool IsJson(string? contentType)
    {
        if (contentType is null)
        {
            return false;
        }

        foreach (var entry in contentType.Split(','))
        {
            if (MediaType().Match(entry.Trim(' ', '\t')) is { Success: true } match
                && match.Groups[1].Value.Equals("application", StringComparison.OrdinalIgnoreCase)
                && (match.Groups[2].Value.Equals("json", StringComparison.OrdinalIgnoreCase)
                    || match.Groups[2].Value.EndsWith("+json", StringComparison.OrdinalIgnoreCase)))
            {
                return true;
            }
        }

        return false;
    }

    [GeneratedRegex("""^([!#$%&'*+.^_`|~0-9A-Za-z-]+)/([!#$%&'*+.^_`|~0-9A-Za-z-]+)([ \t]*;[ \t]*[!#$%&'*+.^_`|~0-9A-Za-z-]+=([!#$%&'*+.^_`|~0-9A-Za-z-]+|"([^"\\\x00-\x1f\x7f]|\\[\x00-\x7f])*"))*\z""", RegexOptions.CultureInvariant)]
    private static partial Regex MediaType();
}

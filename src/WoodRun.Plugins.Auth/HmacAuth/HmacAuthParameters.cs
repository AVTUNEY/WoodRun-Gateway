using System.Text.RegularExpressions;

namespace WoodRun.Plugins.Auth.HmacAuth;

internal readonly partial record struct HmacAuthParameters(string Username, string Algorithm, string Headers, string Signature)
{
    private const int UsernameGroup = 1;
    private const int AlgorithmGroup = 2;
    private const int HeadersGroup = 3;
    private const int SignatureGroup = 4;

    public static HmacAuthParameters? Parse(string? header)
    {
        if (header is null || Pattern().Match(header) is not { Success: true } match)
        {
            return null;
        }

        var groups = match.Groups;
        return new HmacAuthParameters(
            groups[UsernameGroup].Value,
            groups[AlgorithmGroup].Value,
            groups[HeadersGroup].Value,
            groups[SignatureGroup].Value);
    }

    [GeneratedRegex(
        "[ \\t\\n\\v\\f\\r]*[Hh]mac[ \\t\\n\\v\\f\\r]*username=\"(.+)\",[ \\t\\n\\v\\f\\r]*algorithm=\"(.+)\",[ \\t\\n\\v\\f\\r]*headers=\"(.+)\",[ \\t\\n\\v\\f\\r]*signature=\"(.+)\"",
        RegexOptions.CultureInvariant)]
    private static partial Regex Pattern();
}

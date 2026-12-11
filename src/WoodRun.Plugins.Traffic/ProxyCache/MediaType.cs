using System.Text.RegularExpressions;

namespace WoodRun.Plugins.Traffic.ProxyCache;

internal sealed partial record MediaType(string Type, string Subtype, IReadOnlyDictionary<string, string> Parameters)
{
    public static MediaType? Parse(string input)
    {
        if (Pattern().Match(input) is not { Success: true } match)
        {
            return input.Trim() == "*" ? new MediaType("*", "*", new Dictionary<string, string>()) : null;
        }

        var parameters = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var index = 0; index < match.Groups[3].Captures.Count; index++)
        {
            var text = match.Groups[4].Captures[index].Value;
            parameters[match.Groups[3].Captures[index].Value.ToLowerInvariant()] = text.StartsWith('"') ? text[1..^1] : text;
        }

        return new MediaType(match.Groups[1].Value.ToLowerInvariant(), match.Groups[2].Value.ToLowerInvariant(), parameters);
    }

    public bool Matches(MediaType actual) =>
        (Type == "*" || Type == actual.Type) && (Subtype == "*" || Subtype == actual.Subtype)
        && Parameters.Count == actual.Parameters.Count
        && Parameters.All(pair => actual.Parameters.TryGetValue(pair.Key, out var value) && value == pair.Value);

    [GeneratedRegex("""^([!#$%&'*+.^_`|~0-9A-Za-z-]+)/([!#$%&'*+.^_`|~0-9A-Za-z-]+)(?:[ \t]*;[ \t]*([!#$%&'*+.^_`|~0-9A-Za-z-]+)=([!#$%&'*+.^_`|~0-9A-Za-z-]+|"(?:[^"\\]|\\.)*"))*\z""", RegexOptions.CultureInvariant)]
    private static partial Regex Pattern();
}

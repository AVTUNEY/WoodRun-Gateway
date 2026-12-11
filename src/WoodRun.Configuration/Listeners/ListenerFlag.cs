using System.Text.RegularExpressions;

namespace WoodRun.Configuration.Listeners;

internal sealed class ListenerFlag(string usageText, string pattern)
{
    private const string Whitespace = "[ \\t\\n\\v\\f\\r]";

    private readonly Regex _regex = new(Whitespace + "(" + pattern + ")" + Whitespace, RegexOptions.CultureInvariant);

    public string UsageText { get; } = usageText;

    public string? Extract(ref string value)
    {
        var match = _regex.Match(value);
        if (!match.Success)
        {
            return null;
        }

        value = _regex.Replace(value, " ");
        return match.Groups[1].Value;
    }
}

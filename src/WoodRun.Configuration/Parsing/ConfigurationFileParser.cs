using System.Text.RegularExpressions;

namespace WoodRun.Configuration.Parsing;

internal static partial class ConfigurationFileParser
{
    private const char KeySeparator = '=';
    private const char LineContinuation = '\\';
    private const char SectionStart = '[';
    private const char NameReplacement = '_';
    private const string EscapedOctothorpe = @"\#";
    private const string Octothorpe = "#";

    public static OrderedDictionary<string, string> Parse(string content)
    {
        var values = new OrderedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var line in LogicalLines(content))
        {
            AddAssignment(values, LuaWhitespace.StripStart(line));
        }

        return values;
    }

    public static string StripComments(string value)
    {
        var withoutComment = TrailingComment().Replace(value, string.Empty, 1);
        return withoutComment.Replace(EscapedOctothorpe, Octothorpe, StringComparison.Ordinal);
    }

    private static void AddAssignment(OrderedDictionary<string, string> values, string line)
    {
        if (line.StartsWith(SectionStart))
        {
            return;
        }

        var separator = line.IndexOf(KeySeparator, StringComparison.Ordinal);
        if (separator < 0)
        {
            return;
        }

        var key = Variabilize(LuaWhitespace.Strip(line[..separator]));
        var value = LuaWhitespace.Strip(line[(separator + 1)..]);
        values[key] = StripComments(NormalizeNumber(value));
    }

    private static string NormalizeNumber(string value) =>
        LuaNumber.TryParse(value, out var number) ? LuaNumber.Format(number) : value;

    private static string Variabilize(string key) => NonIdentifierCharacter().Replace(key, NameReplacement.ToString());

    private static IEnumerable<string> LogicalLines(string content)
    {
        var pending = string.Empty;
        foreach (var physical in content.Split('\n'))
        {
            if (IsBlankOrComment(physical))
            {
                continue;
            }

            var continuation = ContinuationIndex(physical);
            if (continuation >= 0)
            {
                pending += physical[..continuation];
                continue;
            }

            yield return pending + physical;
            pending = string.Empty;
        }
    }

    private static bool IsBlankOrComment(string line) => LuaWhitespace.IsBlank(line) || CommentLine().IsMatch(line);

    private static int ContinuationIndex(string line)
    {
        var trimmed = LuaWhitespace.StripEnd(line);
        return trimmed.EndsWith(LineContinuation) ? trimmed.Length - 1 : -1;
    }

    [GeneratedRegex(@"[ \t\n\v\f\r]*(?<!\\)#.*$")]
    private static partial Regex TrailingComment();

    [GeneratedRegex(@"^[ \t\n\v\f\r]*[;#]")]
    private static partial Regex CommentLine();

    [GeneratedRegex("[^A-Za-z0-9_]")]
    private static partial Regex NonIdentifierCharacter();
}

using System.Globalization;
using System.Text;

namespace WoodRun.Router.Atc.Parsing;

internal static class PestErrorText
{
    public static string AtPosition(string input, int position, string message)
    {
        var location = SourceLocation.Of(input, position);
        var atBreak = position < input.Length && input[position] is '\n' or '\r';
        var rawLine = SourceLines.LineAt(input, position);
        var line = atBreak ? SourceLines.Visualize(rawLine) : SourceLines.StripBreaks(rawLine);
        var underline = Indent(line, location.Column - 1) + "^---";
        return Single(location, line, underline, message);
    }

    public static string AtSpan(string input, int start, int end, string message)
    {
        var startLocation = SourceLocation.Of(input, start);
        var endLocation = EndLocation(input, end);
        var span = input[start..end];
        var visualize = span.Length > 0 && (span[0] is '\n' or '\r' || span[^1] is '\n' or '\r');
        var lines = SourceLines.LinesOf(input, start, end);
        var line = visualize ? SourceLines.Visualize(lines[0]) : SourceLines.StripBreaks(lines[0]);
        var underline = SpanUnderline(line, startLocation.Column, endLocation.Column);
        if (startLocation.Line == endLocation.Line || lines.Count < 2)
        {
            return Single(startLocation, line, underline, message, endLocation.Line);
        }

        var continued = visualize ? lines[^1] : SourceLines.StripBreaks(lines[^1]);
        return Continued(startLocation, endLocation, line, continued, underline, message);
    }

    public static string ParsingMessage(IReadOnlyList<AtcRule> positives, IReadOnlyList<AtcRule> negatives) =>
        (negatives.Count > 0, positives.Count > 0) switch
        {
            (true, true) => $"unexpected {Enumerate(negatives)}; expected {Enumerate(positives)}",
            (true, false) => $"unexpected {Enumerate(negatives)}",
            (false, true) => $"expected {Enumerate(positives)}",
            _ => "unknown parsing error",
        };

    private static string Enumerate(IReadOnlyList<AtcRule> rules) => rules.Count switch
    {
        1 => rules[0].ToString(),
        2 => $"{rules[0]} or {rules[1]}",
        _ => string.Join(", ", rules.Take(rules.Count - 1)) + ", or " + rules[^1],
    };

    private static SourceLocation EndLocation(string input, int end)
    {
        var location = SourceLocation.Of(input, end);
        if (location.Column != 1 || end == 0)
        {
            return location;
        }

        var back = SourceLocation.Of(input, end - 1);
        return back with { Column = back.Column + 1 };
    }

    private static string SpanUnderline(string line, int start, int end)
    {
        if (start > end)
        {
            (start, end) = (end - 1, start + 1);
        }

        var builder = new StringBuilder(Indent(line, start - 1)).Append('^');
        if (end - start > 1)
        {
            builder.Append('-', end - start - 2).Append('^');
        }

        return builder.ToString();
    }

    private static string Indent(string line, int count)
    {
        var builder = new StringBuilder();
        var column = 0;
        for (var index = 0; index < line.Length && column < count; index++)
        {
            if (char.IsLowSurrogate(line[index]))
            {
                continue;
            }

            builder.Append(line[index] == '\t' ? '\t' : ' ');
            column++;
        }

        return builder.ToString();
    }

    private static string Single(SourceLocation location, string line, string underline, string message, int widestLine = 0)
    {
        var spacing = Spacing(Math.Max(location.Line, widestLine));
        var number = location.Line.ToString(CultureInfo.InvariantCulture).PadLeft(spacing.Length);
        return $"{spacing}--> {location.Line}:{location.Column}\n{spacing} |\n{number} | {line}\n{spacing} | {underline}\n{spacing} |\n{spacing} = {message}";
    }

    private static string Continued(SourceLocation start, SourceLocation end, string line, string continued, string underline, string message)
    {
        var spacing = Spacing(Math.Max(start.Line, end.Line));
        var first = start.Line.ToString(CultureInfo.InvariantCulture).PadLeft(spacing.Length);
        var last = end.Line.ToString(CultureInfo.InvariantCulture).PadLeft(spacing.Length);
        var gap = end.Line - start.Line > 1 ? $"{spacing} | ...\n" : "";
        return $"{spacing}--> {start.Line}:{start.Column}\n{spacing} |\n{first} | {line}\n{gap}{last} | {continued}\n{spacing} | {underline}\n{spacing} |\n{spacing} = {message}";
    }

    private static string Spacing(int line) => new(' ', line.ToString(CultureInfo.InvariantCulture).Length);
}

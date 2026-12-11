using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using WoodRun.Schema.Errors;

namespace WoodRun.Declarative.Lua;

internal static partial class LuaTableWriter
{
    private const char Carriage = '\r';
    private const char NewLine = '\n';
    private const int DecimalEscapeWidth = 3;

    private static readonly HashSet<string> _keywords = new(
        ["and", "break", "do", "else", "elseif", "end", "false", "for", "function", "if", "in", "local", "nil", "not", "or", "repeat", "return", "then", "true", "until", "while"],
        StringComparer.Ordinal);

    public static string Write(ErrorTree tree)
    {
        ArgumentNullException.ThrowIfNull(tree);
        var output = new StringBuilder();
        WriteTree(output, tree);
        return output.ToString();
    }

    public static string QuoteString(string text)
    {
        var equalSigns = LongQuoteLevel(text + "]");
        if ((text.Contains(NewLine, StringComparison.Ordinal) || equalSigns is not null) && !text.Contains(Carriage, StringComparison.Ordinal))
        {
            var equals = new string('=', (equalSigns ?? -1) + 1);
            var body = text.StartsWith(NewLine) ? NewLine + text : text;
            return $"[{equals}[{body}]{equals}]";
        }

        return Quoted(text);
    }

    private static void WriteTree(StringBuilder output, ErrorTree tree)
    {
        var entries = new List<string>();
        var sequence = tree.SequenceLength();
        for (var index = 1; index <= sequence; index++)
        {
            entries.Add(ValueText(tree[index]!));
        }

        var named = tree.Entries.Where(static entry => !entry.Key.IsIndex).OrderBy(static entry => entry.Key.Name, StringComparer.Ordinal);
        entries.AddRange(named.Select(static entry => KeyText(entry.Key.Name!) + "=" + ValueText(entry.Value)));
        var numbered = tree.Entries.Where(entry => entry.Key.IsIndex && (entry.Key.Index < 1 || entry.Key.Index > sequence)).OrderBy(static entry => entry.Key.Index);
        entries.AddRange(numbered.Select(static entry => $"[{entry.Key.Index.ToString(CultureInfo.InvariantCulture)}]=" + ValueText(entry.Value)));
        output.Append('{').AppendJoin(',', entries).Append('}');
    }

    private static string ValueText(ErrorValue value)
    {
        if (value is ErrorTree tree)
        {
            var nested = new StringBuilder();
            WriteTree(nested, tree);
            return nested.ToString();
        }

        return QuoteString(((ErrorMessage)value).Text);
    }

    private static string KeyText(string key)
    {
        if (Identifier().IsMatch(key) && !_keywords.Contains(key))
        {
            return key;
        }

        var quoted = QuoteString(key);
        return quoted.StartsWith('[') ? $"[ {quoted} ]" : $"[{quoted}]";
    }

    private static int? LongQuoteLevel(string text)
    {
        int? level = null;
        foreach (Match match in LongBracket().Matches(text))
        {
            level = Math.Max(level ?? 0, match.Groups[2].Length);
        }

        return level;
    }

    private static string Quoted(string text)
    {
        var output = new StringBuilder("\"");
        for (var position = 0; position < text.Length; position++)
        {
            var character = text[position];
            if (character is '"' or '\\' or NewLine)
            {
                output.Append('\\').Append(character);
            }
            else if (char.IsControl(character) && character < 128)
            {
                var nextIsDigit = position + 1 < text.Length && char.IsAsciiDigit(text[position + 1]);
                var code = ((int)character).ToString(CultureInfo.InvariantCulture);
                output.Append('\\').Append(nextIsDigit ? code.PadLeft(DecimalEscapeWidth, '0') : code);
            }
            else
            {
                output.Append(character);
            }
        }

        return output.Append('"').ToString();
    }

    [GeneratedRegex(@"\A[A-Za-z_][A-Za-z0-9_]*\z")]
    private static partial Regex Identifier();

    [GeneratedRegex(@"([\[\]])(=*)\1")]
    private static partial Regex LongBracket();
}

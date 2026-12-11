using System.Text;

namespace WoodRun.Router.Transform;

internal static class ExpressionText
{
    public const string Or = " || ";
    public const string And = " && ";
    public const string OpEqual = "==";
    public const string OpPrefix = "^=";
    public const string OpPostfix = "=^";
    public const string OpRegex = "~";
    public const string OpIn = "in";

    public static string Escape(string text)
    {
        if (!text.Contains("\"#", StringComparison.Ordinal))
        {
            return "r#\"" + text + "\"#";
        }

        return "\"" + text.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal) + "\"";
    }

    public static void Append(StringBuilder buffer, string separator, string text, bool first)
    {
        if (buffer.Length > 0 && !first)
        {
            buffer.Append(separator);
        }

        buffer.Append(text);
    }

    public static string? ForField(string name, IReadOnlyList<string>? values, Func<string, string> op, Func<string, string, string>? transform = null)
    {
        if (values is null || values.Count == 0)
        {
            return null;
        }

        var buffer = new StringBuilder("(");
        for (var index = 0; index < values.Count; index++)
        {
            var value = values[index];
            var chosen = op(value);
            var text = $"{name} {chosen} {Escape(transform is null ? value : transform(chosen, value))}";
            Append(buffer, Or, text, index == 0);
        }

        return buffer.Append(')').ToString();
    }

    public static string AsciiLower(string text) => string.Create(text.Length, text, static (span, source) =>
    {
        for (var index = 0; index < source.Length; index++)
        {
            span[index] = char.IsAsciiLetterUpper(source[index]) ? (char)(source[index] | 0x20) : source[index];
        }
    });
}

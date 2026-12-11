using System.Globalization;
using System.Text;

namespace WoodRun.Core.Patterns.Translation;

internal sealed class RegexOutput
{
    private const string MetaCharacters = "\\*+?|{}[]()^$.#";
    private const string ClassMetaCharacters = "\\]^-[";
    private readonly StringBuilder _builder = new();

    public int Length => _builder.Length;

    public void Append(string text) => _builder.Append(text);

    public void Wrap(int start, string prefix, string suffix)
    {
        _builder.Insert(start, prefix);
        _builder.Append(suffix);
    }

    public void AppendLiteral(int codePoint) => _builder.Append(Literal(codePoint, MetaCharacters, true));

    public static string ClassLiteral(int codePoint) => Literal(codePoint, ClassMetaCharacters, false);

    public override string ToString() => _builder.ToString();

    private static string Literal(int codePoint, string metaCharacters, bool groupAstral)
    {
        if (codePoint > char.MaxValue)
        {
            var pair = char.ConvertFromUtf32(codePoint);
            var escaped = string.Concat(pair.Select(static unit => Hex(unit)));
            return groupAstral ? "(?:" + escaped + ")" : escaped;
        }
        var character = (char)codePoint;
        if (metaCharacters.Contains(character, StringComparison.Ordinal))
        {
            return "\\" + character;
        }
        if (char.IsControl(character) || char.IsWhiteSpace(character))
        {
            return Hex(character);
        }
        return character.ToString();
    }

    private static string Hex(char unit) => "\\u" + ((int)unit).ToString("X4", CultureInfo.InvariantCulture);
}

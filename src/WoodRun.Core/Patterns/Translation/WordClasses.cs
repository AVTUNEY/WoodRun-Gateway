namespace WoodRun.Core.Patterns.Translation;

internal static class WordClasses
{
    private static readonly string[] _rustUnicodeWordItems =
        ["\\p{L}", "\\p{M}", "\\p{Nd}", "\\p{Pc}", "\\p{Nl}", "\\u200C-\\u200D", "\\u24B6-\\u24E9"];

    public static CharClassBuilder Word(FlagState flags)
    {
        var builder = new CharClassBuilder();
        if (flags.AsciiOnly)
        {
            builder.AddRanges(AsciiClasses.Word);
        }
        else
        {
            builder.AddItems(_rustUnicodeWordItems);
        }
        return builder;
    }

    public static string Boundary(FlagState flags, bool negated)
    {
        if (!flags.AsciiOnly)
        {
            return negated ? "\\B" : "\\b";
        }
        var word = Word(flags).ToPattern();
        return negated
            ? $"(?:(?<={word})(?={word})|(?<!{word})(?!{word}))"
            : $"(?:(?<={word})(?!{word})|(?<!{word})(?={word}))";
    }

    public static string WordStart(FlagState flags, bool half)
    {
        var word = Word(flags).ToPattern();
        return half ? $"(?<!{word})" : $"(?<!{word})(?={word})";
    }

    public static string WordEnd(FlagState flags, bool half)
    {
        var word = Word(flags).ToPattern();
        return half ? $"(?!{word})" : $"(?<={word})(?!{word})";
    }
}

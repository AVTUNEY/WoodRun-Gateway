namespace WoodRun.Core.Patterns.Translation;

internal static class ShorthandClasses
{
    public static bool IsShorthand(TranslationState state, char letter) => letter switch
    {
        'd' or 'D' or 's' or 'S' or 'w' or 'W' => true,
        'h' or 'H' or 'v' or 'V' or 'N' => state.IsPcre,
        _ => false,
    };

    public static void AddTo(TranslationState state, char letter, CharClassBuilder target, bool insideClass)
    {
        var negated = char.IsUpper(letter) || letter == 'N';
        var positive = Positive(state, char.ToLowerInvariant(letter));
        if (!negated)
        {
            target.UnionWith(positive);
            return;
        }
        if (state.Flags.AsciiOnly || letter == 'N')
        {
            target.AddRanges(AsciiClasses.Complement(PositiveRanges(state, char.ToLowerInvariant(letter))));
            return;
        }
        if (insideClass)
        {
            target.AddItem("\\" + letter);
            return;
        }
        target.UnionWith(positive);
        target.Negated = true;
    }

    private static CharClassBuilder Positive(TranslationState state, char letter)
    {
        if (letter == 'w')
        {
            return WordClasses.Word(state.Flags);
        }
        var builder = new CharClassBuilder();
        if (state.Flags.AsciiOnly || letter is 'h' or 'v' or 'n')
        {
            builder.AddRanges(PositiveRanges(state, letter));
        }
        else
        {
            builder.AddItem(letter == 'd' ? "\\d" : "\\s");
        }
        return builder;
    }

    private static CodeRange[] PositiveRanges(TranslationState state, char letter) => letter switch
    {
        'd' => AsciiClasses.Digit,
        's' => AsciiClasses.Space,
        'w' => AsciiClasses.Word,
        'h' => AsciiClasses.PcreHorizontalSpace,
        'v' => AsciiClasses.PcreVerticalSpace,
        'n' => [new CodeRange('\n', '\n')],
        _ => throw TranslationState.Unsupported($"unknown class escape \\{letter} in {(state.IsPcre ? "PCRE" : "Rust")}"),
    };
}

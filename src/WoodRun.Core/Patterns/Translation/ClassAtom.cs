namespace WoodRun.Core.Patterns.Translation;

internal static class ClassAtom
{
    private const int Backspace = 0x08;

    public static int? Read(TranslationState state, CharClassBuilder builder)
    {
        if (state.Reader.Peek() != '\\')
        {
            return state.IsPcre ? state.Reader.Next() : state.Reader.NextCodePoint();
        }
        state.Reader.Next();
        var letter = state.Reader.Next();
        if (ShorthandClasses.IsShorthand(state, letter) && letter != 'N')
        {
            ShorthandClasses.AddTo(state, letter, builder, true);
            return null;
        }
        if (letter is 'p' or 'P')
        {
            builder.AddItems(PropertyEscape.Read(state, letter == 'P'));
            return null;
        }
        return state.IsPcre ? ReadPcre(state, builder, letter) : ReadRust(state, letter);
    }

    private static int? ReadRust(TranslationState state, char letter) =>
        CodePointEscapes.TryRead(state, letter) ?? EscapeTranslator.EscapedLiteral(state, letter);

    private static int? ReadPcre(TranslationState state, CharClassBuilder builder, char letter)
    {
        switch (letter)
        {
            case 'b':
                return Backspace;
            case 'E':
                return null;
            case 'Q':
                AddQuoted(state, builder);
                return null;
            case >= '1' and <= '7':
                return CodePointEscapes.ReadOctalDigits(state, letter - '0', 2);
            default:
                return CodePointEscapes.TryRead(state, letter) ?? EscapeTranslator.EscapedLiteral(state, letter);
        }
    }

    private static void AddQuoted(TranslationState state, CharClassBuilder builder)
    {
        while (!state.Reader.AtEnd && !state.Reader.TryConsume("\\E"))
        {
            var literal = state.Reader.Next();
            builder.AddRange(literal, literal);
        }
    }
}

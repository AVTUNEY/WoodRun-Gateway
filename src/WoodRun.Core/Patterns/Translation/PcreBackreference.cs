namespace WoodRun.Core.Patterns.Translation;

internal static class PcreBackreference
{
    private const int AlwaysBackreferenceBelow = 10;

    public static void Translate(TranslationState state, char letter)
    {
        if (letter is >= '1' and <= '9')
        {
            Numeric(state, letter);
            return;
        }
        var number = letter == 'g' ? ReadG(state) : ReadK(state);
        Emit(state, number);
    }

    private static void Numeric(TranslationState state, char first)
    {
        var start = state.Reader.Position;
        var digits = first + state.Reader.ReadWhile(char.IsAsciiDigit);
        var number = int.Parse(digits, System.Globalization.CultureInfo.InvariantCulture);
        if (number < AlwaysBackreferenceBelow || number <= state.KnownCaptureCount)
        {
            Emit(state, number);
            return;
        }
        if (first > '7')
        {
            throw TranslationState.Unsupported($"invalid escape \\{digits}");
        }
        state.Reader.Position = start;
        state.EmitLiteral(CodePointEscapes.ReadOctalDigits(state, first - '0', 2));
    }

    private static int ReadG(TranslationState state)
    {
        if (state.Reader.Peek() is '<' or '\'')
        {
            throw TranslationState.Unsupported("subroutine calls (\\g<...>) are not supported");
        }
        var text = state.Reader.TryConsume("{")
            ? state.Reader.ReadUntil('}')
            : (state.Reader.TryConsume("-") ? "-" : string.Empty) + state.Reader.ReadWhile(char.IsAsciiDigit);
        return Resolve(state, text);
    }

    private static int ReadK(TranslationState state)
    {
        var terminator = state.Reader.Next() switch
        {
            '<' => '>',
            '\'' => '\'',
            '{' => '}',
            _ => throw TranslationState.Unsupported("\\k must be followed by <name>, 'name' or {name}"),
        };
        return state.ResolveName(state.Reader.ReadUntil(terminator));
    }

    private static int Resolve(TranslationState state, string text)
    {
        if (text.StartsWith('-') && int.TryParse(text[1..], out var relative))
        {
            return state.CaptureCount + 1 - relative;
        }
        return int.TryParse(text, out var absolute) ? absolute : state.ResolveName(text);
    }

    private static void Emit(TranslationState state, int number)
    {
        if (number <= 0)
        {
            throw TranslationState.Unsupported("invalid backreference");
        }
        state.EmitAtom($"\\k<{number}>");
    }
}

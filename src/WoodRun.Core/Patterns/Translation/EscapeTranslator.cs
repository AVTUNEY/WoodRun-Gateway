namespace WoodRun.Core.Patterns.Translation;

internal static class EscapeTranslator
{
    private const string PcreLineBreak = "(?:\\r\\n|[\\n\\u000B\\f\\r\\u0085])";

    public static void Translate(TranslationState state)
    {
        state.Reader.Next();
        if (state.Reader.AtEnd)
        {
            throw TranslationState.Unsupported("pattern ends with a backslash");
        }
        var letter = state.Reader.Next();
        if (TryAssertion(state, letter) || TryClassLike(state, letter))
        {
            return;
        }
        if (state.IsPcre && TryPcreSpecial(state, letter))
        {
            return;
        }
        var codePoint = CodePointEscapes.TryRead(state, letter);
        state.EmitLiteral(codePoint ?? EscapedLiteral(state, letter));
    }

    public static int EscapedLiteral(TranslationState state, char letter)
    {
        if (char.IsAsciiLetterOrDigit(letter))
        {
            throw TranslationState.Unsupported($"unrecognized escape sequence \\{letter}");
        }
        if (!state.IsPcre && !char.IsAscii(letter))
        {
            throw TranslationState.Unsupported($"unrecognized escape sequence \\{letter}");
        }
        return letter;
    }

    private static bool TryClassLike(TranslationState state, char letter)
    {
        if (ShorthandClasses.IsShorthand(state, letter))
        {
            var builder = new CharClassBuilder();
            ShorthandClasses.AddTo(state, letter, builder, false);
            state.EmitAtom(builder.ToPattern());
            return true;
        }
        if (letter is not ('p' or 'P'))
        {
            return false;
        }
        var property = new CharClassBuilder();
        property.AddItems(PropertyEscape.Read(state, letter == 'P'));
        state.EmitAtom(property.ToPattern());
        return true;
    }

    private static bool TryAssertion(TranslationState state, char letter)
    {
        var assertion = letter switch
        {
            'A' => "\\A",
            'z' => "\\z",
            'Z' or 'G' when state.IsPcre => "\\" + letter,
            'b' when !state.IsPcre && state.Reader.Peek() == '{' => RustSpecialBoundary(state),
            'b' => WordClasses.Boundary(state.Flags, false),
            'B' => WordClasses.Boundary(state.Flags, true),
            '<' when !state.IsPcre => WordClasses.WordStart(state.Flags, false),
            '>' when !state.IsPcre => WordClasses.WordEnd(state.Flags, false),
            _ => null,
        };
        if (assertion is null)
        {
            return false;
        }
        state.EmitAtom(assertion, AtomKind.Assertion);
        return true;
    }

    private static string RustSpecialBoundary(TranslationState state)
    {
        state.Reader.Next();
        return state.Reader.ReadUntil('}') switch
        {
            "start" => WordClasses.WordStart(state.Flags, false),
            "end" => WordClasses.WordEnd(state.Flags, false),
            "start-half" => WordClasses.WordStart(state.Flags, true),
            "end-half" => WordClasses.WordEnd(state.Flags, true),
            var other => throw TranslationState.Unsupported($"unknown word boundary \\b{{{other}}}"),
        };
    }

    private static bool TryPcreSpecial(TranslationState state, char letter)
    {
        switch (letter)
        {
            case 'Q':
                QuoteLiterals(state);
                return true;
            case 'E':
                return true;
            case 'R':
                state.EmitAtom(PcreLineBreak);
                return true;
            case 'K' or 'X' or 'C':
                throw TranslationState.Unsupported($"\\{letter} is not supported");
            case >= '1' and <= '9' or 'g' or 'k':
                PcreBackreference.Translate(state, letter);
                return true;
            default:
                return false;
        }
    }

    private static void QuoteLiterals(TranslationState state)
    {
        while (!state.Reader.AtEnd && !state.Reader.TryConsume("\\E"))
        {
            state.EmitLiteral(state.Reader.Next());
        }
    }
}

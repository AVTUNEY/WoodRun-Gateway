namespace WoodRun.Core.Patterns.Translation;

internal static class TranslationPass
{
    public static TranslationState Run(TranslationState state)
    {
        var reader = state.Reader;
        while (!reader.AtEnd)
        {
            if (SkipExtended(state))
            {
                continue;
            }
            TranslateNext(state, reader.Peek());
        }
        if (state.Frames.Count > 0)
        {
            throw TranslationState.Unsupported("missing ')': unclosed group");
        }
        return state;
    }

    private static void TranslateNext(TranslationState state, char next)
    {
        switch (next)
        {
            case '\\':
                EscapeTranslator.Translate(state);
                break;
            case '[':
                ClassTranslator.Translate(state);
                break;
            case '(':
                GroupTranslator.Open(state);
                break;
            case ')':
                GroupTranslator.Close(state);
                break;
            case '|':
                state.Reader.Next();
                state.Output.Append("|");
                state.ResetAtom();
                break;
            case '*' or '+' or '?' or '{':
                TranslateQuantifierOrBrace(state);
                break;
            default:
                TranslateSimple(state, next);
                break;
        }
    }

    private static void TranslateQuantifierOrBrace(TranslationState state)
    {
        if (!QuantifierTranslator.TryTranslate(state))
        {
            state.Reader.Next();
            state.EmitLiteral('{');
        }
    }

    private static void TranslateSimple(TranslationState state, char next)
    {
        switch (next)
        {
            case '.':
                state.Reader.Next();
                state.EmitAtom(Dot(state));
                break;
            case '^':
                state.Reader.Next();
                state.EmitAtom("^", AtomKind.Assertion);
                break;
            case '$':
                state.Reader.Next();
                state.EmitAtom(!state.IsPcre && !state.Flags.Multiline ? "\\z" : "$", AtomKind.Assertion);
                break;
            default:
                state.EmitLiteral(state.IsPcre ? state.Reader.Next() : state.Reader.NextCodePoint());
                break;
        }
    }

    private static string Dot(TranslationState state)
    {
        if (state.IsPcre)
        {
            return ".";
        }
        if (state.Flags.AsciiOnly)
        {
            throw TranslationState.Unsupported("'.' in ASCII mode (?-u) can match invalid UTF-8");
        }
        return state.Flags.Crlf && !state.Flags.DotAll ? "[^\\r\\n]" : ".";
    }

    private static bool SkipExtended(TranslationState state)
    {
        if (!state.Flags.Extended)
        {
            return false;
        }
        var next = state.Reader.Peek();
        if (next == '#')
        {
            state.Reader.ReadWhile(static c => c != '\n');
            return true;
        }
        if (!char.IsWhiteSpace(next))
        {
            return false;
        }
        state.Reader.Next();
        return true;
    }
}

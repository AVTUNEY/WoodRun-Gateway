namespace WoodRun.Core.Patterns.Translation;

internal static class ClassTranslator
{
    private const string PcreWordStartClass = "[[:<:]]";
    private const string PcreWordEndClass = "[[:>:]]";

    public static void Translate(TranslationState state)
    {
        if (state.IsPcre && TryPcreWordBoundaryClass(state))
        {
            return;
        }
        state.Reader.Next();
        var builder = ParseBody(state);
        if (state.IsPcre && state.Flags.IgnoreCase)
        {
            builder.FoldAsciiCase();
        }
        if (!state.IsPcre && builder.HasAstral)
        {
            throw TranslationState.Unsupported("code points above U+FFFF inside character classes are not supported");
        }
        state.EmitAtom(builder.ToPattern());
    }

    private static bool TryPcreWordBoundaryClass(TranslationState state)
    {
        var ascii = state.Flags with { AsciiOnly = true };
        var assertion = state.Reader.TryConsume(PcreWordStartClass) ? WordClasses.WordStart(ascii, false)
            : state.Reader.TryConsume(PcreWordEndClass) ? WordClasses.WordEnd(ascii, false)
            : null;
        if (assertion is null)
        {
            return false;
        }
        state.EmitAtom(assertion, AtomKind.Assertion);
        return true;
    }

    private static CharClassBuilder ParseBody(TranslationState state)
    {
        var builder = new CharClassBuilder { Negated = state.Reader.TryConsume("^") };
        var first = true;
        while (true)
        {
            SkipRustExtendedWhitespace(state);
            if (state.Reader.AtEnd)
            {
                throw TranslationState.Unsupported("unclosed character class");
            }
            if (state.Reader.Peek() == ']' && !first)
            {
                state.Reader.Next();
                return builder;
            }
            first = false;
            ParseItem(state, builder);
        }
    }

    private static void ParseItem(TranslationState state, CharClassBuilder builder)
    {
        if (state.Reader.Peek() == '[' && (TryPosix(state, builder) || TryRustNested(state, builder)))
        {
            return;
        }
        RejectRustSetOperation(state);
        var start = ClassAtom.Read(state, builder);
        if (start is null)
        {
            RejectRangeFromClass(state);
            return;
        }
        if (state.Reader.Peek() != '-' || state.Reader.Peek(1) is ']' or '\0')
        {
            builder.AddRange(start.Value, start.Value);
            return;
        }
        RejectRustSetOperation(state);
        state.Reader.Next();
        var end = ClassAtom.Read(state, builder) ?? throw TranslationState.Unsupported("invalid range in character class");
        if (end < start)
        {
            throw TranslationState.Unsupported("range out of order in character class");
        }
        builder.AddRange(start.Value, end);
    }

    private static void RejectRangeFromClass(TranslationState state)
    {
        if (state.Reader.Peek() == '-' && state.Reader.Peek(1) is not (']' or '\0'))
        {
            throw TranslationState.Unsupported("invalid range in character class");
        }
    }

    private static bool TryPosix(TranslationState state, CharClassBuilder builder)
    {
        if (!state.Reader.StartsWith("[:"))
        {
            return false;
        }
        var start = state.Reader.Position;
        state.Reader.Position += 2;
        var name = state.Reader.ReadWhile(static c => c is not (':' or ']'));
        var negated = name.StartsWith('^');
        var ranges = state.Reader.TryConsume(":]") ? AsciiClasses.Posix(negated ? name[1..] : name) : null;
        if (ranges is null && !state.IsPcre)
        {
            state.Reader.Position = start;
            return false;
        }
        if (ranges is null)
        {
            throw TranslationState.Unsupported($"unknown POSIX class name '{name}'");
        }
        builder.AddRanges(negated ? AsciiClasses.Complement(ranges) : ranges);
        return true;
    }

    private static bool TryRustNested(TranslationState state, CharClassBuilder builder)
    {
        if (state.IsPcre)
        {
            return false;
        }
        state.Reader.Next();
        builder.UnionWith(ParseBody(state));
        return true;
    }

    private static void RejectRustSetOperation(TranslationState state)
    {
        if (!state.IsPcre && (state.Reader.StartsWith("&&") || state.Reader.StartsWith("--") || state.Reader.StartsWith("~~")))
        {
            throw TranslationState.Unsupported("character class set operations (&&, --, ~~) are not supported");
        }
    }

    private static void SkipRustExtendedWhitespace(TranslationState state)
    {
        while (!state.IsPcre && state.Flags.Extended && !state.Reader.AtEnd)
        {
            if (char.IsWhiteSpace(state.Reader.Peek()))
            {
                state.Reader.Next();
            }
            else if (state.Reader.Peek() == '#')
            {
                state.Reader.ReadWhile(static c => c != '\n');
            }
            else
            {
                return;
            }
        }
    }
}

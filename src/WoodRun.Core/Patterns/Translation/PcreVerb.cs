namespace WoodRun.Core.Patterns.Translation;

internal static class PcreVerb
{
    private static readonly string[] _droppableAtStart = ["LIMIT_MATCH=", "LIMIT_DEPTH=", "LIMIT_HEAP=", "LIMIT_RECURSION=", "NO_JIT"];

    public static void Translate(TranslationState state)
    {
        if (!state.IsPcre)
        {
            throw TranslationState.Unsupported("repetition operator missing expression");
        }
        state.Reader.Next();
        var verb = state.Reader.ReadUntil(')');
        if (verb is "FAIL" or "F")
        {
            state.EmitAtom("(?!)", AtomKind.Assertion);
            return;
        }
        if (state.Output.Length == 0 && _droppableAtStart.Any(verb.StartsWith))
        {
            return;
        }
        throw TranslationState.Unsupported($"PCRE verb (*{verb}) is not supported");
    }
}

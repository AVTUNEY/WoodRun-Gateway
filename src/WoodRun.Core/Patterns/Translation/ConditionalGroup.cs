namespace WoodRun.Core.Patterns.Translation;

internal static class ConditionalGroup
{
    public static void Open(TranslationState state, int start)
    {
        var reader = state.Reader;
        string[] assertions = ["?=", "?!", "?<=", "?<!"];
        var assertion = assertions.FirstOrDefault(reader.StartsWith);
        if (assertion is not null)
        {
            reader.Position += assertion.Length;
            GroupTranslator.Push(state, start, "(?(", GroupKind.Conditional);
            GroupTranslator.Push(state, state.Output.Length, assertion, GroupKind.Lookaround);
            return;
        }
        var condition = reader.ReadUntil(')');
        var number = GroupNumber(state, condition);
        GroupTranslator.Push(state, start, $"(?({number})", GroupKind.Conditional);
    }

    private static int GroupNumber(TranslationState state, string condition)
    {
        if (int.TryParse(condition, out var number))
        {
            return number;
        }
        if (condition.StartsWith('R') || condition == "DEFINE")
        {
            throw TranslationState.Unsupported("recursion conditions and DEFINE are not supported");
        }
        var name = condition.Trim('<', '>', '\'');
        return state.ResolveName(name);
    }
}

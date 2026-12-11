namespace WoodRun.Core.Patterns.Translation;

internal static class GroupNames
{
    private const int PcreMaxNameLength = 32;

    public static void Validate(TranslationState state, string name)
    {
        var valid = name.Length > 0
            && (char.IsAsciiLetter(name[0]) || name[0] == '_')
            && name.All(c => char.IsAsciiLetterOrDigit(c) || c == '_' || (!state.IsPcre && c is '.' or '[' or ']'));
        if (!valid || (state.IsPcre && name.Length > PcreMaxNameLength))
        {
            throw TranslationState.Unsupported($"invalid capture group name '{name}'");
        }
    }
}

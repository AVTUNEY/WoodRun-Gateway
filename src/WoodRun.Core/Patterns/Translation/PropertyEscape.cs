namespace WoodRun.Core.Patterns.Translation;

internal static class PropertyEscape
{
    public static string[] Read(TranslationState state, bool negated)
    {
        var name = state.Reader.TryConsume("{") ? state.Reader.ReadUntil('}') : state.Reader.Next().ToString();
        if (name.StartsWith('^'))
        {
            negated = !negated;
            name = name[1..];
        }
        return UnicodeProperties.ClassItems(name, negated, state.IsPcre);
    }
}

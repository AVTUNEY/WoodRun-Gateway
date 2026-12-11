namespace WoodRun.Schema.EntityChecks;

internal sealed record CheckedField(string Name, bool IsRequired)
{
    public static IReadOnlyList<CheckedField> AllRequired(IEnumerable<string> names) =>
        [.. names.Select(static name => new CheckedField(name, true))];

    public static IReadOnlyList<CheckedField> NoneRequired(IEnumerable<string> names) =>
        [.. names.Select(static name => new CheckedField(name, false))];
}

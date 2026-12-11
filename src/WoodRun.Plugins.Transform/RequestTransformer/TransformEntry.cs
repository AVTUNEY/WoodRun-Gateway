using WoodRun.Pdk.Templates;

namespace WoodRun.Plugins.Transform.RequestTransformer;

internal sealed record TransformEntry(string Name, LuaTemplate? Value)
{
    public static (string? Name, string? Value) Split(string entry)
    {
        var colon = entry.IndexOf(':', StringComparison.Ordinal);
        if (colon == 0)
        {
            return (null, null);
        }

        if (colon < 0)
        {
            return (entry, "");
        }

        var value = colon;
        while (value < entry.Length && entry[value] == ':')
        {
            value++;
        }

        return (entry[..colon], entry[value..]);
    }

    public static IReadOnlyList<TransformEntry> Compile(IReadOnlyList<string> entries) =>
        [.. entries.Select(static entry => Split(entry) is ({ } name, var value)
            ? new TransformEntry(name, string.IsNullOrEmpty(value) ? null : LuaTemplate.Compile(value))
            : new TransformEntry("", null))];

    public string? Render(TemplateEnvironment environment) => Value?.Render(environment);
}

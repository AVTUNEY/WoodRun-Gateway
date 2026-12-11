namespace WoodRun.Core.Patterns;

public sealed class CompatMatch(int index, IReadOnlyList<string?> groups, IReadOnlyDictionary<string, int> names)
{
    public int Index { get; } = index;

    public IReadOnlyList<string?> Groups { get; } = groups;

    public IReadOnlyDictionary<string, int> Names { get; } = names;

    public string Value => Groups[0] ?? "";

    public string? Named(string name) => Names.TryGetValue(name, out var number) ? Groups[number] : null;
}

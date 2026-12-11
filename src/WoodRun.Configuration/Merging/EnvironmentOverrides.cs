namespace WoodRun.Configuration.Merging;

internal sealed class EnvironmentOverrides(IReadOnlyDictionary<string, string> variables)
{
    private const string Prefix = "WOODRUN_";

    public IEnumerable<string> PropertyNames =>
        variables.Keys
            .Where(static name => name.Length > Prefix.Length && name.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase))
            .Select(static name => name[Prefix.Length..].ToLowerInvariant());

    public string? Find(string property) =>
        variables.TryGetValue(Prefix + property.ToUpperInvariant(), out var value) ? value : null;
}

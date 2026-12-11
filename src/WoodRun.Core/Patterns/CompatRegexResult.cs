namespace WoodRun.Core.Patterns;

public sealed record CompatRegexResult
{
    public CompatRegex? Regex { get; private init; }

    public string? Error { get; private init; }

    public static CompatRegexResult Ok(CompatRegex regex) => new() { Regex = regex };

    public static CompatRegexResult Fail(string error) => new() { Error = error };
}

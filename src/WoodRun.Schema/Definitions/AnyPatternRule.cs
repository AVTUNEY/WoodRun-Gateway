namespace WoodRun.Schema.Definitions;

public sealed record AnyPatternRule(IReadOnlyList<LuaPattern> Patterns, string? Error = null);

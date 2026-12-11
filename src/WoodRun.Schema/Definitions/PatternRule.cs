namespace WoodRun.Schema.Definitions;

public sealed record PatternRule(LuaPattern Pattern, string? Error = null);

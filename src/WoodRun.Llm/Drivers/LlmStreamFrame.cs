using WoodRun.Llm.Analytics;

namespace WoodRun.Llm.Drivers;

public readonly record struct LlmStreamFrame(string? Formatted, string? Error = null, LlmTokenUsage? Usage = null);

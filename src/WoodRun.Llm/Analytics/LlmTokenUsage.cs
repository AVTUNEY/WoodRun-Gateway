namespace WoodRun.Llm.Analytics;

public sealed record LlmTokenUsage(double? PromptTokens, double? CompletionTokens);

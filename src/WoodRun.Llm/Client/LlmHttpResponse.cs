namespace WoodRun.Llm.Client;

public readonly record struct LlmHttpResponse(int Status, string? Body, string? Error);

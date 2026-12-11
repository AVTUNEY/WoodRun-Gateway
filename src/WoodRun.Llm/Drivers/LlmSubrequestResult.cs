namespace WoodRun.Llm.Drivers;

public readonly record struct LlmSubrequestResult(string? Body, int Status, string? Error);

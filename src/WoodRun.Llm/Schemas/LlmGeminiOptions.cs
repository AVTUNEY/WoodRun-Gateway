namespace WoodRun.Llm.Schemas;

public sealed record LlmGeminiOptions
{
    public string? ApiEndpoint { get; init; }

    public string? ProjectId { get; init; }

    public string? LocationId { get; init; }
}

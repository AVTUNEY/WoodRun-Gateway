namespace WoodRun.Llm.Schemas;

public sealed record LlmModelConfig
{
    public static LlmModelConfig Unspecified { get; } = new() { Provider = LlmProviders.Unspecified, Name = LlmProviders.Unspecified };

    public string Provider { get; init; } = "";

    public string? Name { get; init; }

    public LlmModelOptions? Options { get; init; }
}

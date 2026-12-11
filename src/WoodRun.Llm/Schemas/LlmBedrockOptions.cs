namespace WoodRun.Llm.Schemas;

public sealed record LlmBedrockOptions
{
    public string? AwsRegion { get; init; }
}

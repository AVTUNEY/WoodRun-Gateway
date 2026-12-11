namespace WoodRun.Llm.Schemas;

public sealed record LlmHuggingfaceOptions
{
    public bool? UseCache { get; init; }

    public bool? WaitForModel { get; init; }
}

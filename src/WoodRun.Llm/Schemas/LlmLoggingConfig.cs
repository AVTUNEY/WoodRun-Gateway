namespace WoodRun.Llm.Schemas;

public sealed record LlmLoggingConfig
{
    public bool LogStatistics { get; init; }

    public bool LogPayloads { get; init; }
}

namespace WoodRun.Llm.Client;

public sealed record LlmHttpOptions
{
    public static LlmHttpOptions Default { get; } = new();

    public TimeSpan? Timeout { get; init; }

    public bool HttpsVerify { get; init; } = true;

    public string? HttpProxy { get; init; }

    public string? HttpsProxy { get; init; }
}

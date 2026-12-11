namespace WoodRun.Llm.Drivers;

public readonly record struct LlmIdentityResult(ILlmIdentity? Identity, string? Error)
{
    public static LlmIdentityResult None { get; } = new(null, null);
}

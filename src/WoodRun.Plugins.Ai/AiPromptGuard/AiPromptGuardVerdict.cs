namespace WoodRun.Plugins.Ai.AiPromptGuard;

internal readonly record struct AiPromptGuardVerdict(AiPromptGuardOutcome Outcome, string? Message = null, AiPromptGuardPattern? Pattern = null)
{
    public static AiPromptGuardVerdict Allowed { get; } = new(AiPromptGuardOutcome.Allowed);

    public static AiPromptGuardVerdict Reject(string message) => new(AiPromptGuardOutcome.Rejected, message);

    public static AiPromptGuardVerdict Fail(string message) => new(AiPromptGuardOutcome.Failed, message);

    public static AiPromptGuardVerdict Broken(AiPromptGuardPattern pattern) => new(AiPromptGuardOutcome.BadPattern, pattern.Error, pattern);
}

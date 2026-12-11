using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Ai.AiPromptGuard;

internal sealed class AiPromptGuardRules
{
    public const string Blocked = "prompt pattern is blocked";
    public const string NotAllowed = "prompt doesn't match any allowed pattern";

    private readonly AiPromptGuardPattern[] _deny;
    private readonly AiPromptGuardPattern[] _allow;
    private readonly bool _justPickLatest;
    private readonly bool _matchAllRoles;

    private AiPromptGuardRules(AiPromptGuardPattern[] deny, AiPromptGuardPattern[] allow, bool justPickLatest, bool matchAllRoles)
    {
        _deny = deny;
        _allow = allow;
        _justPickLatest = justPickLatest;
        _matchAllRoles = matchAllRoles;
    }

    public static AiPromptGuardRules Create(AiPromptGuardConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return new AiPromptGuardRules(
            [.. (config.DenyPatterns ?? []).Select(AiPromptGuardPattern.Compile)],
            [.. (config.AllowPatterns ?? []).Select(AiPromptGuardPattern.Compile)],
            config.AllowAllConversationHistory,
            config.MatchAllRoles);
    }

    public AiPromptGuardVerdict Check(JsonObject request)
    {
        var (prompts, failure) = AiPromptGuardPrompts.Collect(request, _justPickLatest, _matchAllRoles);
        if (prompts is null)
        {
            return failure;
        }

        foreach (var pattern in _deny)
        {
            if (pattern.Regex is not { } regex)
            {
                return AiPromptGuardVerdict.Broken(pattern);
            }

            if (regex.IsMatch(prompts))
            {
                return AiPromptGuardVerdict.Reject(Blocked);
            }
        }

        return _allow.Length == 0 ? AiPromptGuardVerdict.Allowed : CheckAllowed(prompts);
    }

    private AiPromptGuardVerdict CheckAllowed(string prompts)
    {
        foreach (var pattern in _allow)
        {
            if (pattern.Regex is not { } regex)
            {
                return AiPromptGuardVerdict.Broken(pattern);
            }

            if (regex.IsMatch(prompts))
            {
                return AiPromptGuardVerdict.Allowed;
            }
        }

        return AiPromptGuardVerdict.Reject(NotAllowed);
    }
}

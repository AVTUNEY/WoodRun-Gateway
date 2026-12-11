using System.Text.Json.Nodes;
using WoodRun.Plugins.Ai.AiPromptGuard;

namespace WoodRun.Plugins.Ai.Tests.AiPromptGuard;

public sealed class AiPromptGuardUnitTests
{
    private const string Pattern = "pa..ern";

    public static TheoryData<string, bool, bool, bool> Cases { get; } = new()
    {
        { "chat", false, false, true },
        { "chat", false, false, false },
        { "chat", true, false, true },
        { "chat", true, false, false },
        { "chat", true, true, true },
        { "chat", true, true, false },
        { "completions", false, false, true },
        { "completions", false, false, false },
    };

    [Theory(DisplayName = "ai-prompt-guard: (unit) allows a user request when nothing is set")]
    [InlineData("chat")]
    [InlineData("completions")]
    public void Allows_without_patterns(string requestType)
    {
        Assert.NotEmpty(requestType);
        var request = new AiPromptGuardUnitRequest().Append("user", "pattern");

        Assert.Null(Check(request, new AiPromptGuardConfig()));
    }

    [Theory(DisplayName = "ai-prompt-guard: (unit) conf.allow_patterns is set, allows a matching user request")]
    [MemberData(nameof(Cases))]
    public void Allows_a_matching_request(string requestType, bool hasHistory, bool matchAllRoles, bool hasDenyPatterns)
    {
        Assert.NotEmpty(requestType);
        var request = new AiPromptGuardUnitRequest().Append(Role(matchAllRoles), "pattern");
        if (hasHistory)
        {
            request.Append("user", "no match");
        }

        Assert.Null(Check(request, AllowConfig(hasHistory, matchAllRoles, hasDenyPatterns)));
    }

    [Theory(DisplayName = "ai-prompt-guard: (unit) conf.allow_patterns is set, denies an unmatched user request")]
    [MemberData(nameof(Cases))]
    public void Denies_an_unmatched_request(string requestType, bool hasHistory, bool matchAllRoles, bool hasDenyPatterns)
    {
        Assert.NotEmpty(requestType);
        var request = new AiPromptGuardUnitRequest().Append("user", "no match");
        if (hasHistory)
        {
            request.Append("user", "no match");
        }
        else
        {
            request.Append(Role(matchAllRoles), "pattern").Append("user", "no match");
        }

        Assert.Equal(AiPromptGuardRules.NotAllowed, Check(request, AllowConfig(hasHistory, matchAllRoles, hasDenyPatterns)));
    }

    [Theory(DisplayName = "ai-prompt-guard: (unit) conf.deny_patterns is set, denies a matching user request")]
    [MemberData(nameof(Cases))]
    public void Denies_a_matching_request(string requestType, bool hasHistory, bool matchAllRoles, bool hasAllowPatterns)
    {
        Assert.NotEmpty(requestType);
        var request = new AiPromptGuardUnitRequest().Append(Role(matchAllRoles), "pattern");
        if (hasHistory)
        {
            request.Append("user", "no match");
        }

        Assert.Equal(AiPromptGuardRules.Blocked, Check(request, DenyConfig(hasHistory, hasAllowPatterns)));
    }

    [Theory(DisplayName = "ai-prompt-guard: (unit) conf.deny_patterns is set, allows unmatched user request")]
    [MemberData(nameof(Cases))]
    public void Allows_an_unmatched_request(string requestType, bool hasHistory, bool matchAllRoles, bool hasAllowPatterns)
    {
        Assert.NotEmpty(requestType);
        var role = Role(matchAllRoles);
        var request = new AiPromptGuardUnitRequest().Append(role, "allow match");
        if (hasHistory)
        {
            request.Append("user", "no match");
        }
        else
        {
            request.Append(role, "pattern").Append(role, "allow match");
        }

        Assert.Null(Check(request, DenyConfig(hasHistory, hasAllowPatterns)));
    }

    private static string Role(bool matchAllRoles) => matchAllRoles ? "system" : "user";

    private static AiPromptGuardConfig AllowConfig(bool hasHistory, bool matchAllRoles, bool hasDenyPatterns) => new()
    {
        AllowPatterns = [Pattern],
        DenyPatterns = hasDenyPatterns ? ["deny match"] : null,
        AllowAllConversationHistory = !hasHistory,
        MatchAllRoles = matchAllRoles,
    };

    private static AiPromptGuardConfig DenyConfig(bool hasHistory, bool hasAllowPatterns) => new()
    {
        DenyPatterns = [Pattern],
        AllowPatterns = hasAllowPatterns ? ["allow match"] : null,
        AllowAllConversationHistory = !hasHistory,
    };

    private static string? Check(AiPromptGuardUnitRequest request, AiPromptGuardConfig config)
    {
        var verdict = AiPromptGuardRules.Create(config).Check(request.Body);
        Assert.NotEqual(AiPromptGuardOutcome.BadPattern, verdict.Outcome);
        Assert.NotEqual(AiPromptGuardOutcome.Failed, verdict.Outcome);
        return verdict.Outcome == AiPromptGuardOutcome.Allowed ? null : verdict.Message;
    }
}

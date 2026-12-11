using WoodRun.Llm.Adapters;
using WoodRun.Llm.Filters;

namespace WoodRun.Plugins.Ai.AiPromptGuard;

internal sealed record AiPromptGuardConfig
{
    public IReadOnlyList<string>? AllowPatterns { get; init; }

    public IReadOnlyList<string>? DenyPatterns { get; init; }

    public bool AllowAllConversationHistory { get; init; }

    public int MaxRequestBodySize { get; init; } = AiPluginConfig.DefaultMaxRequestBodySize;

    public bool MatchAllRoles { get; init; }

    public string LlmFormat { get; init; } = LlmFormatAdapterRegistry.OpenAiFormat;
}

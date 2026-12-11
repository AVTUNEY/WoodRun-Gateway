using WoodRun.Llm.Filters;

namespace WoodRun.Plugins.Ai.AiPromptTemplate;

internal sealed record AiPromptTemplateConfig
{
    public IReadOnlyList<AiPromptTemplateEntry> Templates { get; init; } = [];

    public bool AllowUntemplatedRequests { get; init; } = true;

    public bool LogOriginalRequest { get; init; }

    public int MaxRequestBodySize { get; init; } = AiPluginConfig.DefaultMaxRequestBodySize;
}

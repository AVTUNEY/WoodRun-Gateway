using WoodRun.Llm.Adapters;
using WoodRun.Llm.Filters;

namespace WoodRun.Plugins.Ai.AiPromptDecorator;

internal sealed record AiPromptDecoratorConfig
{
    public AiPromptDecoratorPrompts Prompts { get; init; } = new();

    public int MaxRequestBodySize { get; init; } = AiPluginConfig.DefaultMaxRequestBodySize;

    public string LlmFormat { get; init; } = LlmFormatAdapterRegistry.OpenAiFormat;
}

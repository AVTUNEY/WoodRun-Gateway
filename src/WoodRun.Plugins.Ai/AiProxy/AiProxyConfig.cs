using WoodRun.Llm.Filters;

namespace WoodRun.Plugins.Ai.AiProxy;

internal sealed record AiProxyConfig
{
    public string ResponseStreaming { get; init; } = AiPluginConfig.AllowStreaming;

    public int MaxRequestBodySize { get; init; } = AiPluginConfig.DefaultMaxRequestBodySize;

    public bool ModelNameHeader { get; init; } = true;

    public string LlmFormat { get; init; } = AiProxySchema.OpenAiFormat;
}

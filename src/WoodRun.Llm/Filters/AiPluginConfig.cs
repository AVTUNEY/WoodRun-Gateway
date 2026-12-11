using WoodRun.Llm.Schemas;

namespace WoodRun.Llm.Filters;

public sealed record AiPluginConfig
{
    public const string AllowStreaming = "allow";
    public const string DenyStreaming = "deny";
    public const string AlwaysStream = "always";
    public const int DefaultMaxRequestBodySize = 8192;

    public required string PluginName { get; init; }

    public required string PluginId { get; init; }

    public LlmConfig? Llm { get; init; }

    public int MaxRequestBodySize { get; init; } = DefaultMaxRequestBodySize;

    public string? LlmFormat { get; init; }

    public string ResponseStreaming { get; init; } = AllowStreaming;

    public bool ModelNameHeader { get; init; } = true;
}

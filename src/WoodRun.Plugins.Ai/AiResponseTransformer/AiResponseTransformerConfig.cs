using WoodRun.Llm.Filters;

namespace WoodRun.Plugins.Ai.AiResponseTransformer;

internal sealed record AiResponseTransformerConfig : IAiTransformerConfig
{
    public string Prompt { get; init; } = "";

    public string? TransformationExtractPattern { get; init; }

    public int HttpTimeout { get; init; } = AiTransformerFields.DefaultHttpTimeout;

    public bool HttpsVerify { get; init; } = true;

    public int MaxRequestBodySize { get; init; } = AiPluginConfig.DefaultMaxRequestBodySize;

    public string? HttpProxyHost { get; init; }

    public int? HttpProxyPort { get; init; }

    public bool ParseLlmResponseJsonInstructions { get; init; }

    public string? HttpsProxyHost { get; init; }

    public int? HttpsProxyPort { get; init; }
}

using WoodRun.Llm.Filters;

namespace WoodRun.Plugins.Ai.AiRequestTransformer;

internal sealed record AiRequestTransformerConfig : IAiTransformerConfig
{
    public string Prompt { get; init; } = "";

    public string? TransformationExtractPattern { get; init; }

    public int HttpTimeout { get; init; } = AiTransformerFields.DefaultHttpTimeout;

    public bool HttpsVerify { get; init; } = true;

    public int MaxRequestBodySize { get; init; } = AiPluginConfig.DefaultMaxRequestBodySize;

    public string? HttpProxyHost { get; init; }

    public int? HttpProxyPort { get; init; }

    public string? HttpsProxyHost { get; init; }

    public int? HttpsProxyPort { get; init; }
}

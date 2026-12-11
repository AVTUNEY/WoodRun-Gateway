namespace WoodRun.Plugins.Ai;

internal interface IAiTransformerConfig
{
    string Prompt { get; }

    string? TransformationExtractPattern { get; }

    int HttpTimeout { get; }

    bool HttpsVerify { get; }

    int MaxRequestBodySize { get; }

    string? HttpProxyHost { get; }

    int? HttpProxyPort { get; }

    string? HttpsProxyHost { get; }

    int? HttpsProxyPort { get; }
}

namespace WoodRun.Llm.Schemas;

public sealed record LlmAuthConfig
{
    public const string QueryLocation = "query";
    public const string BodyLocation = "body";

    public string? HeaderName { get; init; }

    public string? HeaderValue { get; init; }

    public string? ParamName { get; init; }

    public string? ParamValue { get; init; }

    public string? ParamLocation { get; init; }

    public bool AzureUseManagedIdentity { get; init; }

    public string? AzureClientId { get; init; }

    public string? AzureClientSecret { get; init; }

    public string? AzureTenantId { get; init; }

    public bool GcpUseServiceAccount { get; init; }

    public string? GcpServiceAccountJson { get; init; }

    public string? AwsAccessKeyId { get; init; }

    public string? AwsSecretAccessKey { get; init; }

    public bool AllowOverride { get; init; }
}

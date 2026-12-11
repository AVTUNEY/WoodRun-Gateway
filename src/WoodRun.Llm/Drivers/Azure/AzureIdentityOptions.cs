namespace WoodRun.Llm.Drivers.Azure;

internal sealed record AzureIdentityOptions
{
    public const string ClientIdVariable = "AZURE_CLIENT_ID";
    public const string ClientSecretVariable = "AZURE_CLIENT_SECRET";
    public const string TenantIdVariable = "AZURE_TENANT_ID";

    public static AzureIdentityOptions Default { get; } = new();

    public string AuthorityHost { get; init; } = "https://login.microsoftonline.com";

    public string InstanceMetadataUrl { get; init; } = "http://169.254.169.254/metadata/identity/oauth2/token";

    public string Resource { get; init; } = "https://cognitiveservices.azure.com";

    public TimeSpan RefreshMargin { get; init; } = TimeSpan.FromMinutes(5);

    public Func<string, string?> ReadEnvironment { get; init; } = Environment.GetEnvironmentVariable;
}

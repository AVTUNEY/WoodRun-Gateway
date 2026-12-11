namespace WoodRun.Llm.Drivers.Azure;

internal sealed record AzureCredentials(string? ClientId, string? ClientSecret, string? TenantId)
{
    public bool UsesClientSecret => ClientId is not null && ClientSecret is not null && TenantId is not null;
}

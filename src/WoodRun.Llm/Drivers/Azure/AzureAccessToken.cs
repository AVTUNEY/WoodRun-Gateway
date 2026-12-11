namespace WoodRun.Llm.Drivers.Azure;

internal sealed record AzureAccessToken(string Value, DateTimeOffset ExpiresAt);

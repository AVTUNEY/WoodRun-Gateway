namespace WoodRun.Plugins.Serverless.AzureFunctions;

internal sealed record AzureFunctionsConfig
{
    public double? Timeout { get; init; } = 600000;

    public double? Keepalive { get; init; } = 60000;

    public bool Https { get; init; } = true;

    public bool HttpsVerify { get; init; }

    public string? Apikey { get; init; }

    public string? Clientid { get; init; }

    public required string Appname { get; init; }

    public string Hostdomain { get; init; } = "azurewebsites.net";

    public string? Routeprefix { get; init; } = "api";

    public required string Functionname { get; init; }
}

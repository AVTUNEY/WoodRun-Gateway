namespace WoodRun.Plugins.Traffic.Acme;

internal sealed record AcmeRedisExtraOptions
{
    public string Namespace { get; init; } = "";

    public double ScanCount { get; init; } = 10;
}

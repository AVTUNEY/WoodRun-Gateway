namespace WoodRun.Plugins.Traffic.Acme;

internal sealed record AcmeShmStorageConfig
{
    public string? ShmName { get; init; } = "woodrun";
}

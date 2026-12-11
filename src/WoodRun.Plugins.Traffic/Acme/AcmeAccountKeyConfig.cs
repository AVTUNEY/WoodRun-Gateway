namespace WoodRun.Plugins.Traffic.Acme;

internal sealed record AcmeAccountKeyConfig
{
    public string KeyId { get; init; } = "";

    public string? KeySet { get; init; }
}

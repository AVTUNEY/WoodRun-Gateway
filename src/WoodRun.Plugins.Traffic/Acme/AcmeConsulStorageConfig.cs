namespace WoodRun.Plugins.Traffic.Acme;

internal sealed record AcmeConsulStorageConfig
{
    public bool Https { get; init; }

    public string? Host { get; init; }

    public int? Port { get; init; }

    public string? KvPath { get; init; }

    public double? Timeout { get; init; }

    public string? Token { get; init; }
}

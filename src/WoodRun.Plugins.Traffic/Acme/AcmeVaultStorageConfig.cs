namespace WoodRun.Plugins.Traffic.Acme;

internal sealed record AcmeVaultStorageConfig
{
    public bool Https { get; init; }

    public string? Host { get; init; }

    public int? Port { get; init; }

    public string? KvPath { get; init; }

    public double? Timeout { get; init; }

    public string? Token { get; init; }

    public bool TlsVerify { get; init; } = true;

    public string? TlsServerName { get; init; }

    public string AuthMethod { get; init; } = "token";

    public string? AuthPath { get; init; }

    public string? AuthRole { get; init; }

    public string? JwtPath { get; init; }
}

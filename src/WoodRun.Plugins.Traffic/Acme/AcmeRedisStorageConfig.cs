namespace WoodRun.Plugins.Traffic.Acme;

internal sealed record AcmeRedisStorageConfig
{
    public string? Host { get; init; }

    public int? Port { get; init; }

    public int? Timeout { get; init; }

    public string? Username { get; init; }

    public string? Password { get; init; }

    public int? Database { get; init; }

    public bool Ssl { get; init; }

    public bool SslVerify { get; init; }

    public string? ServerName { get; init; }

    public AcmeRedisExtraOptions ExtraOptions { get; init; } = new();
}

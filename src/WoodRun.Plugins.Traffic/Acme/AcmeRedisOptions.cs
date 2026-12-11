namespace WoodRun.Plugins.Traffic.Acme;

internal sealed record AcmeRedisOptions
{
    private const string DefaultHost = "127.0.0.1";
    private const int DefaultPort = 6379;
    private const int DefaultScanCount = 10;

    public string Host { get; init; } = DefaultHost;

    public int Port { get; init; } = DefaultPort;

    public int? Database { get; init; }

    public string? Auth { get; init; }

    public bool Ssl { get; init; }

    public bool SslVerify { get; init; }

    public string? SslServerName { get; init; }

    public string Namespace { get; init; } = "";

    public long ScanCount { get; init; } = DefaultScanCount;

    public string? Username { get; init; }

    public string? Password { get; init; }

    public static AcmeRedisOptions Adapt(AcmeRedisStorageConfig config) => new()
    {
        Host = config.Host ?? DefaultHost,
        Port = config.Port ?? DefaultPort,
        Database = config.Database,
        Auth = config.Password,
        Ssl = config.Ssl,
        SslVerify = config.SslVerify,
        SslServerName = config.ServerName,
        Username = config.Username,
        Password = config.Password,
        Namespace = config.ExtraOptions.Namespace,
        ScanCount = (long)config.ExtraOptions.ScanCount,
    };
}

namespace WoodRun.Pdk.Redis;

public sealed record RedisSettings
{
    public string? Host { get; init; }

    public int Port { get; init; } = 6379;

    public int Timeout { get; init; } = 2000;

    public string? Username { get; init; }

    public string? Password { get; init; }

    public int Database { get; init; }

    public bool Ssl { get; init; }

    public bool SslVerify { get; init; }

    public string? ServerName { get; init; }

    public string PoolKey => $"{Host}:{Port};{Database}";
}

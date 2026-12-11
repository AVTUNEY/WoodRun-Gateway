namespace WoodRun.Data.Postgres.Connection;

public sealed record PostgresOptions
{
    public string Host { get; init; } = "127.0.0.1";

    public int Port { get; init; } = 5432;

    public string Database { get; init; } = "woodrun";

    public string? Schema { get; init; }

    public string User { get; init; } = "woodrun";

    public string? Password { get; init; }

    public bool Ssl { get; init; }

    public bool SslVerify { get; init; }

    public int TimeoutMilliseconds { get; init; } = 5000;

    public int? PoolSize { get; init; }
}

using WoodRun.Configuration.Building;

namespace WoodRun.Configuration;

public sealed record PostgresSettings
{
    public string? Host { get; init; }

    public double? Port { get; init; }

    public string? Database { get; init; }

    public string? Schema { get; init; }

    public double? Timeout { get; init; }

    public string? User { get; init; }

    public string? Password { get; init; }

    public bool Ssl { get; init; }

    public bool SslVerify { get; init; }

    public double? MaxConcurrentQueries { get; init; }

    public double? SemaphoreTimeout { get; init; }

    public double? KeepaliveTimeout { get; init; }

    public double? PoolSize { get; init; }

    public double? Backlog { get; init; }

    internal static PostgresSettings From(ConfigurationTable values, string prefix) => new()
    {
        Host = values.GetString(prefix + "host"),
        Port = values.GetNumber(prefix + "port"),
        Database = values.GetString(prefix + "database"),
        Schema = values.GetString(prefix + "schema"),
        Timeout = values.GetNumber(prefix + "timeout"),
        User = values.GetString(prefix + "user"),
        Password = values.GetString(prefix + "password"),
        Ssl = values.GetBoolean(prefix + "ssl"),
        SslVerify = values.GetBoolean(prefix + "ssl_verify"),
        MaxConcurrentQueries = values.GetNumber(prefix + "max_concurrent_queries"),
        SemaphoreTimeout = values.GetNumber(prefix + "semaphore_timeout"),
        KeepaliveTimeout = values.GetNumber(prefix + "keepalive_timeout"),
        PoolSize = values.GetNumber(prefix + "pool_size"),
        Backlog = values.GetNumber(prefix + "backlog"),
    };
}

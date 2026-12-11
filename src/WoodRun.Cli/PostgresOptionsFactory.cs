using WoodRun.Configuration;
using WoodRun.Data.Postgres.Connection;

namespace WoodRun.Cli;

public static class PostgresOptionsFactory
{
    private const int DefaultPort = 5432;
    private const int DefaultTimeoutMilliseconds = 5000;

    public static PostgresOptions From(PostgresSettings settings, double? timeoutMilliseconds = null)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var defaults = new PostgresOptions();
        return new PostgresOptions
        {
            Host = settings.Host ?? defaults.Host,
            Port = (int)(settings.Port ?? DefaultPort),
            Database = settings.Database ?? defaults.Database,
            Schema = string.IsNullOrEmpty(settings.Schema) ? null : settings.Schema,
            User = settings.User ?? defaults.User,
            Password = settings.Password,
            Ssl = settings.Ssl,
            SslVerify = settings.SslVerify,
            TimeoutMilliseconds = (int)(timeoutMilliseconds ?? settings.Timeout ?? DefaultTimeoutMilliseconds),
            PoolSize = settings.PoolSize is { } poolSize ? (int)poolSize : null,
        };
    }
}

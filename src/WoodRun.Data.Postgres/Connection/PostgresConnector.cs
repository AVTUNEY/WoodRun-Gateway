using Npgsql;

namespace WoodRun.Data.Postgres.Connection;

public sealed class PostgresConnector : IAsyncDisposable
{
    private const string ApplicationName = "woodrun";
    private const string UtcTimeZone = "UTC";
    private const string DefaultSchema = "public";
    private const int MillisecondsPerSecond = 1000;

    private readonly NpgsqlDataSource _dataSource;

    private PostgresConnector(NpgsqlDataSource dataSource, PostgresOptions options)
    {
        _dataSource = dataSource;
        Options = options;
    }

    public PostgresOptions Options { get; }

    public string Schema { get; private set; } = DefaultSchema;

    public string ServerVersion { get; private set; } = "unknown";

    public static async Task<PostgresConnector> ConnectAsync(PostgresOptions options, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);
        var connector = new PostgresConnector(DataSource(options), options);
        await connector.InitializeAsync(cancellationToken);
        return connector;
    }

    public ValueTask<NpgsqlConnection> OpenAsync(CancellationToken cancellationToken = default) =>
        _dataSource.OpenConnectionAsync(cancellationToken);

    public async Task<int> ExecuteAsync(string sql, CancellationToken cancellationToken = default, params NpgsqlParameter[] parameters)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddRange(parameters);
        return await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async ValueTask DisposeAsync() => await _dataSource.DisposeAsync();

    private async Task InitializeAsync(CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand("SELECT CURRENT_SCHEMA, current_setting('server_version_num')", connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        await reader.ReadAsync(cancellationToken);
        Schema = Options.Schema ?? (reader.IsDBNull(0) ? DefaultSchema : reader.GetString(0));
        ServerVersion = PostgresVersion.MajorMinor(int.Parse(reader.GetString(1), System.Globalization.CultureInfo.InvariantCulture));
    }

    private static NpgsqlDataSource DataSource(PostgresOptions options)
    {
        var timeout = Math.Max(1, (options.TimeoutMilliseconds + MillisecondsPerSecond - 1) / MillisecondsPerSecond);
        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = options.Host,
            Port = options.Port,
            Database = options.Database,
            Username = options.User,
            Password = options.Password,
            ApplicationName = ApplicationName,
            Timeout = timeout,
            CommandTimeout = timeout,
            Timezone = UtcTimeZone,
            IncludeErrorDetail = true,
            SslMode = !options.Ssl ? SslMode.Disable : options.SslVerify ? SslMode.VerifyFull : SslMode.Require,
        };
        if (options.Schema is { } schema)
        {
            builder.SearchPath = schema;
        }

        if (options.PoolSize is { } poolSize)
        {
            builder.MaxPoolSize = poolSize;
        }

        return new NpgsqlDataSourceBuilder(builder.ConnectionString).Build();
    }

    public async Task<bool> CanConnectAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = await OpenAsync(cancellationToken);
            return true;
        }
        catch (Exception exception) when (exception is Npgsql.NpgsqlException or TimeoutException)
        {
            return false;
        }
    }
}

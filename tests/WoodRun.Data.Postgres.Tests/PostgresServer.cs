using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Npgsql;
using WoodRun.Data.Postgres.Connection;

namespace WoodRun.Data.Postgres.Tests;

public sealed class PostgresServer : IAsyncLifetime
{
    public const string Image = "postgres:16-alpine";
    private const int ContainerPort = 5432;
    private const string User = "woodrun";
    private const string Password = "woodrun";

    private readonly IContainer _container = new ContainerBuilder(Image)
        .WithEnvironment("POSTGRES_USER", User)
        .WithEnvironment("POSTGRES_PASSWORD", Password)
        .WithEnvironment("POSTGRES_DB", User)
        .WithPortBinding(ContainerPort, assignRandomHostPort: true)
        .WithWaitStrategy(Wait.ForUnixContainer().UntilCommandIsCompleted("pg_isready", "-h", "127.0.0.1", "-U", User, "-d", User))
        .Build();

    private int _databases;

    public int Port => _container.GetMappedPublicPort(ContainerPort);

    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync();
        await WaitUntilReadyAsync();
    }

    public async Task<PostgresOptions> CreateDatabaseAsync()
    {
        var name = "test_" + Interlocked.Increment(ref _databases).ToString(System.Globalization.CultureInfo.InvariantCulture);
        await using var connection = new NpgsqlConnection(ConnectionString(User));
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand($"CREATE DATABASE {name}", connection);
        await command.ExecuteNonQueryAsync();
        return Options(name);
    }

    public PostgresOptions Options(string database) =>
        new() { Host = "127.0.0.1", Port = Port, Database = database, User = User, Password = Password };

    public async Task<string> DumpSchemaAsync(string database)
    {
        var result = await _container.ExecAsync(["pg_dump", "-U", User, "--schema-only", "--no-owner", "--no-privileges", database]);
        return result.Stdout;
    }

    public async ValueTask DisposeAsync() => await _container.DisposeAsync();

    private string ConnectionString(string database) =>
        new NpgsqlConnectionStringBuilder { Host = "127.0.0.1", Port = Port, Username = User, Password = Password, Database = database }.ConnectionString;

    private async Task WaitUntilReadyAsync()
    {
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                await using var connection = new NpgsqlConnection(ConnectionString(User));
                await connection.OpenAsync();
                return;
            }
            catch (NpgsqlException) when (attempt < 50)
            {
                await Task.Delay(200);
            }
        }
    }
}

using Npgsql;
using WoodRun.Data.Postgres.Connection;
using WoodRun.Data.Postgres.Migrations;
using WoodRun.Data.Postgres.Strategy;
using WoodRun.Schema;
using WoodRun.Schema.Entities;

namespace WoodRun.Data.Postgres.Tests.Strategy;

internal sealed class StrategyDatabase(PostgresConnector connector, SchemaRegistry registry, string workspaceId) : IAsyncDisposable
{
    public PostgresConnector Connector { get; } = connector;

    public string WorkspaceId { get; } = workspaceId;

    public StrategyOptions Options => new() { WorkspaceId = WorkspaceId };

    public static async Task<StrategyDatabase> CreateAsync(PostgresServer server)
    {
        var connector = await PostgresConnector.ConnectAsync(await server.CreateDatabaseAsync());
        await new MigrationRunner(connector, MigrationCatalog.All, TimeProvider.System, static _ => { }).BootstrapAsync(null, CancellationToken.None);
        await using var connection = await connector.OpenAsync();
        await using var command = new NpgsqlCommand("SELECT id FROM workspaces WHERE name = 'default'", connection);
        var workspace = ((Guid)(await command.ExecuteScalarAsync())!).ToString();
        return new StrategyDatabase(connector, EntitySchemas.Build(), workspace);
    }

    public PostgresStrategy For(string entity) => new(Connector, registry.Get(entity)!, TimeProvider.System);

    public ValueTask DisposeAsync() => Connector.DisposeAsync();
}

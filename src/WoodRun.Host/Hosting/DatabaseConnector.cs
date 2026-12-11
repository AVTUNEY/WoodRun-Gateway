using System.Threading.Channels;
using Npgsql;
using WoodRun.Admin.Node;
using WoodRun.Cli;
using WoodRun.Configuration;
using WoodRun.Data.Postgres.Connection;
using WoodRun.Data.Postgres.Dao;
using WoodRun.Data.Postgres.Events;
using WoodRun.Data.Postgres.Maintenance;
using WoodRun.Data.Postgres.Migrations;
using WoodRun.Data.Postgres.Snapshots;
using WoodRun.Data.Postgres.Sync;
using WoodRun.Declarative.Loading;
using WoodRun.Schema.Vaults;

namespace WoodRun.Host.Hosting;

internal static class DatabaseConnector
{
    public static async Task<(NodeDatabase? Database, DatabaseSnapshot? Snapshot, string? Error)> ConnectAsync(WoodRunConfiguration configuration, DeclarativeConfigLoader loader, string nodeId, VaultSetup vaults, CancellationToken cancellationToken)
    {
        PostgresConnector? connector = null;
        try
        {
            connector = await PostgresConnector.ConnectAsync(PostgresOptionsFactory.From(configuration.Database.Postgres), cancellationToken);
            var runner = new MigrationRunner(connector, MigrationCatalog.For(configuration.LoadedPlugins), TimeProvider.System, static _ => { });
            if (StateError(await runner.StateAsync(cancellationToken)) is { } stateError)
            {
                await connector.DisposeAsync();
                return (null, null, stateError);
            }

            var (database, snapshot, loadError) = await OpenAsync(configuration, loader, connector, nodeId, vaults, cancellationToken);
            if (database is null)
            {
                await connector.DisposeAsync();
            }

            return (database, snapshot, loadError);
        }
        catch (Exception exception) when (exception is NpgsqlException or TimeoutException)
        {
            if (connector is not null)
            {
                await connector.DisposeAsync();
            }

            return (null, null, MigrationMessages.StrategyPrefix + exception.Message);
        }
    }

    private static async Task<(NodeDatabase? Database, DatabaseSnapshot? Snapshot, string? Error)> OpenAsync(WoodRunConfiguration configuration, DeclarativeConfigLoader loader, PostgresConnector connector, string nodeId, VaultSetup vaults, CancellationToken cancellationToken)
    {
        var changes = Channel.CreateUnbounded<EntityChange>(new UnboundedChannelOptions { SingleReader = true });
        var entities = GatewayNode.DatabaseEntities(loader);
        var daos = await DaoRegistry.CreateAsync(connector, loader.Entities, entities, TimeProvider.System, change => changes.Writer.TryWrite(change), cancellationToken);
        var events = new ClusterEvents(connector, nodeId, DatabaseSyncOptionsFactory.Events(configuration));
        await events.InitializeAsync(cancellationToken);
        var snapshotLoader = new DatabaseSnapshotLoader(daos, loader.Entities, SnapshotEntities(loader), vaults);
        var (snapshot, error) = await snapshotLoader.LoadAsync(cancellationToken);
        if (snapshot is null)
        {
            return (null, null, error?.Message);
        }

        var cleanup = configuration.Listeners.Admin.Length > 0 ? TtlCleanup.For(connector, daos, entities) : null;
        var parts = new DatabaseSyncParts(daos, snapshotLoader, events, cleanup, changes.Reader);
        return (new NodeDatabase(connector, daos, parts), snapshot, null);
    }

    private static readonly HashSet<string> _requestTimeEntities = new(StringComparer.Ordinal) { "oauth2_tokens", "oauth2_authorization_codes", "sessions", "session_metadatas" };

    private static IReadOnlyList<string> SnapshotEntities(DeclarativeConfigLoader loader) =>
        [.. loader.KnownEntities.Where(name => !_requestTimeEntities.Contains(name) && (!loader.Entities.PluginEntityNames.Contains(name) || loader.Entities.Get(name)?.Definition.DbExport != false))];

    private static string? StateError(SchemaState state) =>
        state.NeedsBootstrap ? MigrationMessages.NeedsBootstrap
        : state.NewMigrations is not null ? MigrationMessages.NewAvailable
        : null;
}

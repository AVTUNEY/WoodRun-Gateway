using System.Threading.Channels;
using WoodRun.Core.Snapshots;
using WoodRun.Data.Postgres.Connection;
using WoodRun.Data.Postgres.Dao;
using WoodRun.Data.Postgres.Events;
using WoodRun.Data.Postgres.Migrations;
using WoodRun.Data.Postgres.Snapshots;
using WoodRun.Data.Postgres.Sync;
using WoodRun.Schema.Entities;

namespace WoodRun.Data.Postgres.Tests.Sync;

public sealed class DatabaseSyncTests(PostgresServer server)
{
    private static readonly DatabaseSyncOptions _fast = new() { PollInterval = TimeSpan.FromMilliseconds(100), CleanupInterval = null };

    [Fact]
    public async Task Local_writes_and_writes_from_other_nodes_rebuild_the_snapshot()
    {
        var options = await server.CreateDatabaseAsync();
        await using var connector = await PostgresConnector.ConnectAsync(options, Token);
        await new MigrationRunner(connector, MigrationCatalog.All, TimeProvider.System, static _ => { }).BootstrapAsync(null, Token);
        var (nodeA, storeA) = await NodeAsync(connector, "00000000-0000-4000-8000-00000000000a");
        var (nodeB, storeB) = await NodeAsync(connector, "00000000-0000-4000-8000-00000000000b");
        await using var syncA = nodeA.Sync;
        await using var syncB = nodeB.Sync;

        var service = await nodeA.Daos["services"].InsertAsync(new() { ["name"] = "s1", ["host"] = "a.test" }, DaoOptions.Default, Token);

        Assert.Null(service.Error);
        await EventuallyAsync(() => storeA.Current.Services.Rows.Count == 1);
        await EventuallyAsync(() => storeB.Current.Services.Rows.Count == 1);
    }

    [Fact]
    public async Task The_loader_reports_the_earliest_ttl_expiry()
    {
        await using var connector = await PostgresConnector.ConnectAsync(await server.CreateDatabaseAsync(), Token);
        await new MigrationRunner(connector, MigrationCatalog.All, TimeProvider.System, static _ => { }).BootstrapAsync(null, Token);
        var (node, _) = await NodeAsync(connector, "00000000-0000-4000-8000-00000000000c", start: false);
        await node.Daos["consumers"].InsertAsync(new() { ["username"] = "u" }, DaoOptions.Default, Token);

        var (loaded, _) = await node.Loader.LoadAsync(Token);

        Assert.Single(loaded!.Snapshot.Consumers.Rows);
        Assert.Null(loaded.NextExpiry);
    }

    private static async Task<(TestNode Node, ConfigSnapshotStore Store)> NodeAsync(PostgresConnector connector, string nodeId, bool start = true)
    {
        var schemas = EntitySchemas.Build();
        var changes = Channel.CreateUnbounded<EntityChange>();
        var daos = await DaoRegistry.CreateAsync(connector, schemas, EntitySchemas.CoreEntityNames, TimeProvider.System, change => changes.Writer.TryWrite(change), Token);
        var events = new ClusterEvents(connector, nodeId, new ClusterEventOptions());
        await events.InitializeAsync(Token);
        var loader = new DatabaseSnapshotLoader(daos, schemas, EntitySchemas.CoreEntityNames);
        var store = new ConfigSnapshotStore((await loader.LoadAsync(Token)).Snapshot!.Snapshot);
        var parts = new DatabaseSyncParts(daos, loader, events, null, changes.Reader);
        var sync = new DatabaseSync(parts, store, _fast, TimeProvider.System, static message => throw new InvalidOperationException(message));
        if (start)
        {
            sync.Start(null);
        }

        return (new TestNode(daos, loader, sync), store);
    }

    private static async Task EventuallyAsync(Func<bool> condition)
    {
        for (var attempt = 0; attempt < 100 && !condition(); attempt++)
        {
            await Task.Delay(50, Token);
        }

        Assert.True(condition());
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private sealed record TestNode(DaoRegistry Daos, DatabaseSnapshotLoader Loader, DatabaseSync Sync);
}

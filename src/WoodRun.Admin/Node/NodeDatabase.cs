using WoodRun.Core.Snapshots;
using WoodRun.Data.Postgres.Connection;
using WoodRun.Data.Postgres.Dao;
using WoodRun.Data.Postgres.Events;
using WoodRun.Data.Postgres.Sync;

namespace WoodRun.Admin.Node;

public sealed class NodeDatabase(PostgresConnector connector, DaoRegistry daos, DatabaseSyncParts syncParts) : IAsyncDisposable
{
    public PostgresConnector Connector { get; } = connector;

    public DaoRegistry Daos { get; } = daos;

    public DatabaseSyncParts SyncParts { get; } = syncParts;

    public DatabaseSync? Sync { get; private set; }

    public DatabaseSync StartSync(ConfigSnapshotStore snapshots, DatabaseSyncOptions options, TimeSpan? firstExpiry, Action<string> warn, Action<ClusterEvent>? onNodeEvent = null, Action? onRebuilt = null)
    {
        ArgumentNullException.ThrowIfNull(snapshots);
        Sync = new DatabaseSync(SyncParts, snapshots, options, TimeProvider.System, warn) { OnNodeEvent = onNodeEvent, OnRebuilt = onRebuilt };
        Sync.Start(firstExpiry);
        return Sync;
    }

    public async ValueTask DisposeAsync()
    {
        if (Sync is not null)
        {
            await Sync.DisposeAsync();
        }

        await Connector.DisposeAsync();
    }
}

using System.Threading.Channels;
using WoodRun.Data.Postgres.Dao;
using WoodRun.Data.Postgres.Events;
using WoodRun.Data.Postgres.Maintenance;
using WoodRun.Data.Postgres.Snapshots;

namespace WoodRun.Data.Postgres.Sync;

public sealed record DatabaseSyncParts(
    DaoRegistry Daos,
    DatabaseSnapshotLoader Loader,
    ClusterEvents Events,
    TtlCleanup? Cleanup,
    ChannelReader<EntityChange> Changes);

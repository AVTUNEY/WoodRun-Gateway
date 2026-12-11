using WoodRun.Admin.Entities;
using WoodRun.Admin.Stores;
using WoodRun.Core.Snapshots;
using WoodRun.Declarative.Loading;

namespace WoodRun.Admin.Node;

public sealed class GatewayNode
{
    public GatewayNode(DeclarativeConfigLoader loader, ConfigSnapshotStore snapshots, NodeInfo info, TimeProvider? time = null, NodeDatabase? database = null)
    {
        ArgumentNullException.ThrowIfNull(loader);
        ArgumentNullException.ThrowIfNull(snapshots);
        ArgumentNullException.ThrowIfNull(info);
        Loader = loader;
        Snapshots = snapshots;
        Info = info;
        Time = time ?? TimeProvider.System;
        Catalog = new EntityCatalog(loader.Entities, database is null ? loader.KnownEntities : DatabaseEntities(loader));
        Database = database;
        Store = database is null ? new SnapshotEntityStore(this) : new PostgresEntityStore(database.Daos);
    }

    public NodeDatabase? Database { get; }

    public TimeSpan? FirstExpiry { get; init; }

    public IUpstreamHealth? UpstreamHealth { get; set; }

    public WoodRun.Schema.Vaults.VaultSetup Vaults { get; init; } = WoodRun.Schema.Vaults.VaultSetup.None;

    public DeclarativeConfigLoader Loader { get; }

    public ConfigSnapshotStore Snapshots { get; }

    public NodeInfo Info { get; }

    public TimeProvider Time { get; }

    internal EntityCatalog Catalog { get; }

    internal IEntityStore Store { get; }

    internal ServerStatistics Statistics { get; } = new();

    public IList<ExtensionEndpoint> Extensions { get; } = [];

    public IReadOnlyDictionary<string, long> ConnectionStatistics() => Statistics.Counters();

    public static IReadOnlyList<string> DatabaseEntities(DeclarativeConfigLoader loader)
    {
        ArgumentNullException.ThrowIfNull(loader);
        return [.. loader.KnownEntities.Union(WoodRun.Schema.Entities.EntitySchemas.CoreEntityNames, StringComparer.Ordinal)];
    }

    internal EntityReader Reader() => new(Snapshots.Current, Catalog);
}

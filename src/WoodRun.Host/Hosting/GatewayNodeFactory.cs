using WoodRun.Admin.Node;
using WoodRun.Cli;
using WoodRun.Configuration;
using WoodRun.Core;
using WoodRun.Core.Snapshots;
using WoodRun.Declarative.Loading;
using WoodRun.Declarative.Snapshots;
using WoodRun.Schema.Vaults;

namespace WoodRun.Host.Hosting;

public static class GatewayNodeFactory
{
    public const string PostgresDatabase = "postgres";

    public static async Task<GatewayNodeResult> CreateAsync(WoodRunConfiguration configuration, GatewayPlugins? plugins = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        if (configuration.Database.Database != PostgresDatabase)
        {
            return Create(configuration, plugins);
        }

        plugins ??= GatewayPlugins.Bundled;
        var loader = DeclarativeLoaders.For(configuration, plugins.Schemas);
        var info = Info(configuration, plugins);
        var vaults = VaultSetupFactory.Create(configuration);
        var (database, snapshot, error) = await DatabaseConnector.ConnectAsync(configuration, loader, info.NodeId, vaults, cancellationToken);
        return database is null
            ? GatewayNodeResult.Failure(error!)
            : GatewayNodeResult.Success(new GatewayNode(loader, new ConfigSnapshotStore(snapshot!.Snapshot), info, database: database) { FirstExpiry = snapshot.NextExpiry, Vaults = vaults });
    }

    public static GatewayNodeResult Create(WoodRunConfiguration configuration, GatewayPlugins? plugins = null)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        plugins ??= GatewayPlugins.Bundled;
        var loader = DeclarativeLoaders.For(configuration, plugins.Schemas);
        var vaults = VaultSetupFactory.Create(configuration);
        var (snapshot, error) = InitialSnapshot(configuration.Database, loader, vaults);
        if (snapshot is null)
        {
            return GatewayNodeResult.Failure(error!);
        }

        var node = new GatewayNode(loader, new ConfigSnapshotStore(snapshot), Info(configuration, plugins)) { Vaults = vaults };
        if (configuration.Cluster.Role == ClusterRole.DataPlaneRole && WoodRun.Clustering.ConfigCache.Load(configuration.Prefix) is { } cached)
        {
            ClusterRole.Apply(node, cached);
        }

        return GatewayNodeResult.Success(node);
    }

    private static NodeInfo Info(WoodRunConfiguration configuration, GatewayPlugins plugins) => new()
    {
        NodeId = NodeIdFile.Resolve(configuration.Runtime.NodeId, configuration.Prefix),
        Role = configuration.Cluster.Role,
        Hostname = Environment.MachineName,
        Version = ProductVersion.Current,
        Configuration = ConfigurationJson.From(configuration),
        LogLevel = configuration.Logs.Level,
        AvailablePlugins = plugins.Priorities.Where(plugin => configuration.LoadedPlugins.Contains(plugin.Key)).ToDictionary(StringComparer.Ordinal),
    };

    private static (ConfigSnapshot? Snapshot, string? Error) InitialSnapshot(DatabaseSettings database, DeclarativeConfigLoader loader, VaultSetup vaults)
    {
        var (text, file) = database switch
        {
            { DeclarativeConfigString: { Length: > 0 } inline } => (inline, null),
            { DeclarativeConfig: { Length: > 0 } path } => (ReadFile(path), path),
            _ => ((string?)null, (string?)null),
        };
        if (text is null)
        {
            return file is null ? (ConfigSnapshot.Empty, null) : (null, $"could not read declarative config file {file}");
        }

        var result = loader.ParseString(text, file);
        return result.Configuration is { } configuration
            ? (ConfigSnapshotBuilder.Build(configuration, loader.Entities, vaults), null)
            : (null, $"error parsing declarative config file {file ?? "(inline)"}:\n{result.ErrorText}");
    }

    private static string? ReadFile(string path) => File.Exists(path) ? File.ReadAllText(path) : null;

}

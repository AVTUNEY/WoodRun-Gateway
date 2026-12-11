using Microsoft.Extensions.Logging;
using WoodRun.Admin.Node;
using WoodRun.Configuration;
using WoodRun.Pdk.Plugins;
using WoodRun.Proxy;

namespace WoodRun.Host.Hosting;

internal static class HostPluginServices
{
    private const string PluginQueueLogCategory = "woodrun.queue";

    public static PluginServices Create(WoodRunConfiguration configuration, GatewayNode node, ProxyOptions options, IGatewayStatistics statistics, ILoggerFactory logging) => new()
    {
        Tracing = options.Tracing,
        TemplatesEnabled = !configuration.Values.TryGetValue("untrusted_lua", out var lua) || lua.ToDisplayString() != "off",
        LoggerFactory = logging,
        Queues = new WoodRun.Pdk.Queues.QueueRegistry(TimeProvider.System, logging.CreateLogger(PluginQueueLogCategory)),
        NodeId = node.Info.NodeId,
        Hostname = node.Info.Hostname,
        Statistics = statistics,
        ClusterCounters = node.Database is { } counters ? new WoodRun.Data.Postgres.Counters.PostgresClusterCounters(counters.Connector) : null,
        ResponseClusterCounters = node.Database is { } responseCounters ? new WoodRun.Data.Postgres.Counters.PostgresResponseClusterCounters(responseCounters.Connector) : null,
        Sessions = node.Database is { } sessions ? new WoodRun.Data.Postgres.Sessions.PostgresSessionStore(sessions.Connector) : null,
        Storage = node.Database is { } storage ? new WoodRun.Data.Postgres.Storage.DaoEntityStorage(storage.Daos) : null,
        TrustedIps = options.TrustedIps,
        ServerToken = options.ServerToken,
        ViaHeaderEnabled = options.IsEnabled(ProxyHeaderNames.Via),
        Role = configuration.Cluster.Role,
        DbUpdateFrequency = configuration.Database.UpdateFrequency ?? WoodRun.Data.Postgres.Events.ClusterEventOptions.DefaultPollInterval,
    };
}

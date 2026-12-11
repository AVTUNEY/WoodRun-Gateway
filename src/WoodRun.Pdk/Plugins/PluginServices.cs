using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace WoodRun.Pdk.Plugins;

public sealed record PluginServices
{
    public const string TraditionalRole = "traditional";
    public const string ControlPlaneRole = "control_plane";
    public const string DataPlaneRole = "data_plane";

    private const double DefaultDbUpdateFrequency = 5;

    public static PluginServices Default { get; } = new();

    internal AsyncLocal<Timing.PluginOperations?> ActiveOperations { get; } = new();

    public PluginServices()
    {
        Redis = new Redis.RedisPool(ActiveOperations);
        var sockets = new SocketsHttpHandler { PooledConnectionIdleTimeout = TimeSpan.FromSeconds(60) };
        HttpClient = new HttpMessageInvoker(sockets);
    }

    public IDisposable? ObserveSocketPeer(string host, int port, bool datagram) =>
        ActiveOperations.Value?.SetPeer(Timing.NetworkPeer.Socket(host, port, datagram));

    public Tracing.Instrumentation.TraceOptions? Tracing { get; init; }

    public bool TemplatesEnabled { get; init; } = true;

    public TimeProvider TimeProvider { get; init; } = TimeProvider.System;

    public ILoggerFactory LoggerFactory { get; init; } = NullLoggerFactory.Instance;

    public string NodeId { get; init; } = "";

    public string Hostname { get; init; } = Environment.MachineName;

    public Queues.QueueRegistry Queues { get; init; } = new(TimeProvider.System, NullLogger.Instance);

    public Redis.RedisPool Redis { get; init; }

    public IGatewayStatistics? Statistics { get; init; }

    public Core.Counters.IClusterCounters? ClusterCounters { get; init; }

    public Core.Counters.IClusterCounters? ResponseClusterCounters { get; init; }

    public Core.Sessions.ISessionStore? Sessions { get; init; }

    public Core.Storage.IEntityStorage? Storage { get; init; }

    public string Role { get; init; } = TraditionalRole;

    public double DbUpdateFrequency { get; init; } = DefaultDbUpdateFrequency;

    public bool IsHybridMode => Role is ControlPlaneRole or DataPlaneRole;

    public IReadOnlyList<System.Net.IPNetwork> TrustedIps { get; init; } = [];

    public string ServerToken { get; init; } = "woodrun/" + Core.ProductVersion.Current;

    public bool ViaHeaderEnabled { get; init; } = true;

    public HttpMessageInvoker HttpClient { get; init; }
}

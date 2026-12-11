using Microsoft.Extensions.Logging;
using WoodRun.Pdk.Streams;
using WoodRun.Proxy.Plugins;
using WoodRun.Proxy.Snapshots;
using WoodRun.Router.Snapshot;

namespace WoodRun.Proxy.Streams;

internal sealed class StreamSession(ProxySnapshot snapshot, StreamContext context, TimeProvider time, ILogger logger)
{
    public ProxySnapshot Snapshot { get; } = snapshot;

    public StreamContext Context { get; } = context;

    public ILogger Logger { get; } = logger;

    public TimeProvider Time { get; } = time;

    public TryRecorder Tries { get; } = new(time);

    public StreamCounters Counters { get; } = new();

    public RouteMatch? Match { get; private set; }

    public System.Net.IPAddress? LocalAddress { get; init; }

    public StreamPluginStep[] Collected { get; set; } = [];

    public int CollectedCount { get; set; }

    public long ConnectedAt { get; set; }

    public void TlsVersion(System.Security.Authentication.SslProtocols protocol, string cipher) =>
        Context.TlsNegotiated(WoodRun.Pdk.Logging.LogSerializer.Tls(protocol), cipher);

    public void SecondLayer() => Context.Log.ServerPortKnown = false;

    public void Matched(RouteMatch match)
    {
        Match = match;
        Context.Route = match.Route;
        Context.Service = match.Service;
    }
}

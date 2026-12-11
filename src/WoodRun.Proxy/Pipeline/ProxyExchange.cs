using System.Diagnostics;
using Microsoft.AspNetCore.Http;
using WoodRun.Proxy.Snapshots;
using WoodRun.Router.Snapshot;

namespace WoodRun.Proxy.Pipeline;

internal sealed class ProxyExchange(HttpContext context, ProxyOptions options, ProxySnapshot snapshot)
{
    public HttpContext Context { get; } = context;

    public ProxyOptions Options { get; } = options;

    public ProxySnapshot Snapshot { get; } = snapshot;

    public string RequestId { get; } = RequestIds.Next();

    public System.Net.IPAddress? ClientIp { get; } = ClientAddresses.Client(context, options);

    public long StartedAt { get; } = Stopwatch.GetTimestamp();

    public long? UpstreamStartedAt { get; set; }

    public long? UpstreamHeadersAt { get; set; }

    public RouteMatch? Match { get; set; }

    public ForwardedValues? Forwarded { get; set; }

    public string UpstreamTe { get; set; } = "";

    public string UpstreamUpgrade { get; set; } = "";

    public bool Proxied { get; set; }

    public string? HashCookie { get; set; }

    public Plugins.PluginRun? Plugins { get; set; }

    public Timing.RequestTiming? Timing { get; set; }

    public Plugins.TryRecorder? Tries { get; set; }

    public long RequestSize { get; set; }

    public static long Milliseconds(long from, long to) => (long)Stopwatch.GetElapsedTime(from, to).TotalMilliseconds;
}

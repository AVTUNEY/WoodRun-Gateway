using WoodRun.Pdk.Logging;

namespace WoodRun.Pdk.Streams;

public sealed class StreamLog
{
    public long StartedAtMilliseconds { get; internal set; }

    public long ClientReceived { get; internal set; }

    public long ClientSent { get; internal set; }

    public long UpstreamReceived { get; internal set; }

    public long UpstreamSent { get; internal set; }

    public int UpstreamAttempts { get; internal set; }

    public bool UpstreamConnected { get; internal set; }

    public bool RouteMatched { get; internal set; }

    public bool ServerPortKnown { get; internal set; } = true;

    public long GatewayLatency { get; internal set; }

    public double SessionMilliseconds { get; internal set; }

    public string? TlsVersion { get; internal set; }

    public string? TlsCipher { get; internal set; }

    public IReadOnlyList<UpstreamTry>? Tries { get; internal set; }

    public string WorkspaceName { get; internal set; } = "default";

    public PhaseTimes Phases { get; } = new();
}

namespace WoodRun.Pdk.Logging;

public sealed class RequestLog
{
    public long StartedAtMilliseconds { get; internal set; }

    public double RequestMilliseconds { get; internal set; }

    public long GatewayLatency { get; internal set; }

    public long? WaitingTime { get; internal set; }

    public long? PluginWaitingTime { get; private set; }

    public long ReceiveTime { get; internal set; }

    public string UpstreamUri { get; internal set; } = "";

    public string UpstreamStatus { get; internal set; } = "";

    public long RequestSize { get; internal set; }

    public long ResponseSize { get; internal set; }

    public int? ServerPort { get; internal set; }

    public IReadOnlyList<UpstreamTry>? Tries { get; internal set; }

    public string WorkspaceName { get; internal set; } = "default";

    public PhaseTimes Phases { get; } = new();

    public void RecordPluginWaitingTime(long milliseconds) => PluginWaitingTime = milliseconds;
}

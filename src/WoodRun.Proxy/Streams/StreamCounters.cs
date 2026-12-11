namespace WoodRun.Proxy.Streams;

internal sealed class StreamCounters
{
    public long ClientReceived;
    public long ClientSent;
    public long UpstreamReceived;
    public long UpstreamSent;
    public int UpstreamAttempts;
    public bool UpstreamConnected;
}

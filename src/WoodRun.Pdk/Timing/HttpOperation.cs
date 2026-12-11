using System.Diagnostics;

namespace WoodRun.Pdk.Timing;

internal sealed class HttpOperation(NetworkPeer peer, IDisposable scope, HttpOperation? previous)
{
    public NetworkPeer Peer { get; } = peer;

    public IDisposable Scope { get; } = scope;

    public HttpOperation? Previous { get; } = previous;

    public long Started { get; } = Stopwatch.GetTimestamp();

    public long HeadersStarted { get; set; }
}

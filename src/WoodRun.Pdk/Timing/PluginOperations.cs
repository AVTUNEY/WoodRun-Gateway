using System.Collections.Concurrent;
using System.Diagnostics;

namespace WoodRun.Pdk.Timing;

internal sealed class PluginOperations : IDisposable
{
    private ConcurrentQueue<NetworkMeasurement>? _finished = new();
    private readonly AsyncLocal<NetworkPeer?> _peer = new();

    private readonly PluginNetworkEvents _events;

    public PluginOperations(AsyncLocal<PluginOperations?> current) => _events = new PluginNetworkEvents(this, current);

    public void Dispose() => _events.Dispose();

    public NetworkPeer? Peer => _peer.Value;

    public IDisposable SetPeer(NetworkPeer peer)
    {
        var previous = _peer.Value;
        _peer.Value = peer;
        return new PeerScope(_peer, previous);
    }

    public void Complete(NetworkPeer peer, string? operation, long started, string? serverName = null) =>
        Volatile.Read(ref _finished)?.Enqueue(new(peer, operation, Stopwatch.GetElapsedTime(started), serverName));

    public ConcurrentQueue<NetworkMeasurement> Finish() => Interlocked.Exchange(ref _finished, null)!;
}

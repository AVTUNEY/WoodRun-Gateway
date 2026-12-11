using System.Diagnostics;
using System.Diagnostics.Tracing;

namespace WoodRun.Pdk.Timing;

internal sealed class PluginNetworkEvents(PluginOperations owner, AsyncLocal<PluginOperations?> current) : EventListener
{
    private readonly AsyncLocal<HttpOperation?> _http = new();
    private readonly AsyncLocal<long> _connect = new();
    private readonly AsyncLocal<(long Start, string? Server)> _handshake = new();

    protected override void OnEventSourceCreated(EventSource eventSource)
    {
        if (eventSource.Name is "System.Net.Http" or "System.Net.Sockets" or "System.Net.Security")
        {
            EnableEvents(eventSource, EventLevel.Informational);
        }
    }

    protected override void OnEventWritten(EventWrittenEventArgs data)
    {
        if (current?.Value is not { } active || !ReferenceEquals(active, owner))
        {
            return;
        }

        if (data.EventSource.Name == "System.Net.Http")
        {
            OnHttp(data);
        }
        else if (owner.Peer is { } peer)
        {
            OnSocket(peer, data);
        }
    }

    private void OnHttp(EventWrittenEventArgs data)
    {
        switch (data.EventName)
        {
            case "RequestStart" when data.Payload is [string scheme, string host, int port, ..]:
                var peer = NetworkPeer.Http(scheme, host, port);
                _http.Value = new HttpOperation(peer, owner.SetPeer(peer), _http.Value);
                break;
            case "RequestHeadersStart" when _http.Value is { } request:
                request.HeadersStarted = Stopwatch.GetTimestamp();
                break;
            case "RequestStop" when _http.Value is { } finished:
                owner.Complete(finished.Peer, null, finished.Started);
                if (finished.HeadersStarted != 0)
                {
                    owner.Complete(finished.Peer, "http_request", finished.HeadersStarted);
                }

                finished.Scope.Dispose();
                _http.Value = finished.Previous;
                break;
        }
    }

    private void OnSocket(NetworkPeer peer, EventWrittenEventArgs data)
    {
        switch (data.EventName)
        {
            case "ConnectStart":
                _connect.Value = Stopwatch.GetTimestamp();
                break;
            case "ConnectStop" when _connect.Value != 0:
                owner.Complete(peer, peer.Datagram ? "setpeername" : "connect", _connect.Value);
                _connect.Value = 0;
                break;
            case "HandshakeStart" when data.Payload is [false, string host, ..]:
                _handshake.Value = (Stopwatch.GetTimestamp(), host);
                break;
            case "HandshakeStop" when _handshake.Value is { Start: not 0 } handshake:
                owner.Complete(peer, "sslhandshake", handshake.Start, handshake.Server);
                _handshake.Value = default;
                break;
        }
    }
}

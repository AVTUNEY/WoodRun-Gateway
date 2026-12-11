using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Net.Sockets;
using System.Text;
using Microsoft.Extensions.Logging;

namespace WoodRun.Plugins.Observability;

internal sealed class MetricDatagramSockets
{
    private readonly ConcurrentDictionary<(string Host, int Port), Lazy<Socket>> _sockets = new();

    public bool TryConnect(string host, int port, [NotNullWhen(true)] out Socket? socket, [NotNullWhen(false)] out string? error)
    {
        var entry = _sockets.GetOrAdd((host, port), static key => new Lazy<Socket>(() => Open(key.Host, key.Port)));
        try
        {
            socket = entry.Value;
            error = null;
            return true;
        }
        catch (SocketException exception)
        {
            _sockets.TryRemove(KeyValuePair.Create((host, port), entry));
            socket = null;
            error = exception.Message;
            return false;
        }
    }

    public void Send(Socket socket, string host, int port, string datagram, string plugin, ILogger logger)
    {
        try
        {
            socket.Send(Encoding.UTF8.GetBytes(datagram));
        }
        catch (Exception exception) when (exception is SocketException or ObjectDisposedException)
        {
            Forget(host, port, socket);
            MetricsLog.SendFailed(logger, plugin, host, port, exception.Message);
        }
    }

    private void Forget(string host, int port, Socket socket)
    {
        if (_sockets.TryGetValue((host, port), out var current) && current.IsValueCreated && ReferenceEquals(current.Value, socket))
        {
            _sockets.TryRemove(KeyValuePair.Create((host, port), current));
        }
    }

    private static Socket Open(string host, int port)
    {
        var socket = new Socket(SocketType.Dgram, ProtocolType.Udp);
        socket.Connect(host, port);
        return socket;
    }
}

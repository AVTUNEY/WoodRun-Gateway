using System.Collections.Concurrent;
using System.Net.Sockets;
using Microsoft.Extensions.Logging;

namespace WoodRun.Plugins.Logging;

internal sealed class DatagramSender
{
    private readonly ConcurrentDictionary<(string Host, int Port), Lazy<Socket>> _sockets = new();

    public async Task SendAsync(string plugin, string host, int port, double timeoutMilliseconds, byte[] payload, ILogger logger)
    {
        var socket = _sockets.GetOrAdd((host, port), static key => new Lazy<Socket>(() => Connect(key.Host, key.Port)));
        using var timeout = new CancellationTokenSource(TimeSpan.FromMilliseconds(timeoutMilliseconds));
        try
        {
            await socket.Value.SendAsync(payload, SocketFlags.None, timeout.Token);
        }
        catch (Exception exception) when (exception is SocketException or OperationCanceledException or ObjectDisposedException)
        {
            _sockets.TryRemove(new KeyValuePair<(string, int), Lazy<Socket>>((host, port), socket));
            DeliveryLog.SendFailed(logger, plugin, host, port, exception.Message);
        }
    }

    private static Socket Connect(string host, int port)
    {
        var socket = new Socket(SocketType.Dgram, ProtocolType.Udp);
        socket.Connect(host, port);
        return socket;
    }
}

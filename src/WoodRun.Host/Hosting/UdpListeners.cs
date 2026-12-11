using System.Net;
using System.Net.Sockets;
using Microsoft.Extensions.Logging;
using WoodRun.Configuration;
using WoodRun.Proxy.Streams.Udp;

namespace WoodRun.Host.Hosting;

internal sealed class UdpListeners : IAsyncDisposable
{
    private const string UdpScheme = "udp";

    private readonly List<Socket> _sockets = [];
    private readonly List<Task> _loops = [];
    private readonly CancellationTokenSource _stopping = new();
    private readonly ILoggerFactory _logging = LoggerFactory.Create(static logging => logging.AddSimpleConsole().SetMinimumLevel(LogLevel.Warning));

    public IReadOnlyList<Uri> Addresses { get; private set; } = [];

    public static UdpListeners Start(IEnumerable<Listener> listeners, StreamProxyParts parts)
    {
        var started = new UdpListeners();
        var proxy = new UdpStreamProxy(parts.Snapshots, parts.Options, started._logging.CreateLogger(StreamListeners.LogCategory));
        var addresses = new List<Uri>();
        foreach (var listener in listeners)
        {
            var address = Address(listener);
            var socket = new Socket(address.AddressFamily, SocketType.Dgram, ProtocolType.Udp);
            socket.Bind(new IPEndPoint(address, listener.Port));
            started._sockets.Add(socket);
            started._loops.Add(proxy.RunAsync(socket, started._stopping.Token));
            var bound = (IPEndPoint)socket.LocalEndPoint!;
            addresses.Add(new UriBuilder(UdpScheme, bound.Address.ToString(), bound.Port).Uri);
        }

        started.Addresses = addresses;
        return started;
    }

    public async ValueTask DisposeAsync()
    {
        await _stopping.CancelAsync();
        _sockets.ForEach(static socket => socket.Dispose());
        foreach (var loop in _loops)
        {
            await loop.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }

        _stopping.Dispose();
        _logging.Dispose();
    }

    private static IPAddress Address(Listener listener)
    {
        var host = listener.Ip.Trim('[', ']');
        return string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase) ? IPAddress.Loopback : IPAddress.Parse(host);
    }
}

using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Channels;

namespace WoodRun.Plugins.Logging.Tests.Support;

internal sealed class DatagramLogServer : IAsyncDisposable
{
    private const int MaxDatagram = 65536;

    private readonly Socket _socket;
    private readonly string? _socketPath;
    private readonly Channel<string> _messages = Channel.CreateUnbounded<string>();
    private readonly CancellationTokenSource _stop = new();
    private readonly Task _receiving;

    private DatagramLogServer(Socket socket, string? socketPath)
    {
        _socket = socket;
        _socketPath = socketPath;
        _receiving = ReceiveAsync();
    }

    public int Port => ((IPEndPoint)_socket.LocalEndPoint!).Port;

    public string SocketPath => _socketPath ?? throw new InvalidOperationException("not a unix socket");

    public static DatagramLogServer Udp()
    {
        var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
        socket.Bind(new IPEndPoint(IPAddress.Loopback, 0));
        return new DatagramLogServer(socket, null);
    }

    public static DatagramLogServer Unix()
    {
        var path = Path.Combine(Path.GetTempPath(), "wr-" + Guid.NewGuid().ToString("N")[..12] + ".sock");
        var socket = new Socket(AddressFamily.Unix, SocketType.Dgram, ProtocolType.Unspecified);
        socket.Bind(new UnixDomainSocketEndPoint(path));
        return new DatagramLogServer(socket, path);
    }

    public Task<string> NextAsync() => LogReceiver.NextAsync(_messages.Reader);

    public Task<bool> NothingArrivesAsync() => LogReceiver.NothingArrivesAsync(_messages.Reader);

    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync();
        _socket.Dispose();
        await _receiving.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        _stop.Dispose();
        if (_socketPath is not null)
        {
            File.Delete(_socketPath);
        }
    }

    private async Task ReceiveAsync()
    {
        var buffer = new byte[MaxDatagram];
        while (!_stop.IsCancellationRequested)
        {
            var read = await _socket.ReceiveAsync(buffer, SocketFlags.None, _stop.Token);
            await _messages.Writer.WriteAsync(Encoding.UTF8.GetString(buffer, 0, read), _stop.Token);
        }
    }
}

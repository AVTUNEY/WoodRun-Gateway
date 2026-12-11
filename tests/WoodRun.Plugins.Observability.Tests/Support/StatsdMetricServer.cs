using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Channels;

namespace WoodRun.Plugins.Observability.Tests.Support;

internal sealed class StatsdMetricServer : IAsyncDisposable
{
    private const int MaxDatagram = 65536;

    private readonly Socket _socket = new(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
    private readonly Channel<string> _datagrams = Channel.CreateUnbounded<string>();
    private readonly CancellationTokenSource _stop = new();
    private readonly Task _receiving;

    public StatsdMetricServer()
    {
        _socket.Bind(new IPEndPoint(IPAddress.Loopback, 0));
        _receiving = ReceiveAsync();
    }

    public int Port => ((IPEndPoint)_socket.LocalEndPoint!).Port;

    public Task<string> NextAsync() => StatsdReceiver.NextAsync(_datagrams.Reader);

    public async Task<IReadOnlyList<string>> CollectAsync(int count)
    {
        var datagrams = new List<string>(count);
        while (datagrams.Count < count)
        {
            datagrams.Add(await NextAsync());
        }

        return datagrams;
    }

    public async Task<IReadOnlyList<string>> CollectExactlyAsync(int count)
    {
        var datagrams = await CollectAsync(count);
        Assert.True(await NothingArrivesAsync(), "more datagrams arrived than expected");
        return datagrams;
    }

    public Task<bool> NothingArrivesAsync() => StatsdReceiver.NothingArrivesAsync(_datagrams.Reader);

    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync();
        _socket.Dispose();
        await _receiving.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        _stop.Dispose();
    }

    private async Task ReceiveAsync()
    {
        var buffer = new byte[MaxDatagram];
        while (!_stop.IsCancellationRequested)
        {
            var read = await _socket.ReceiveAsync(buffer, SocketFlags.None, _stop.Token);
            await _datagrams.Writer.WriteAsync(Encoding.UTF8.GetString(buffer, 0, read), _stop.Token);
        }
    }
}

using System.Net;
using System.Net.Sockets;

namespace WoodRun.Host.Tests.Streams;

internal sealed class UdpEchoServer : IAsyncDisposable
{
    private readonly UdpClient _socket = new(new IPEndPoint(IPAddress.Loopback, 0));
    private readonly CancellationTokenSource _stop = new();
    private readonly Task _echoing;

    public UdpEchoServer() => _echoing = EchoAsync();

    public int Port => ((IPEndPoint)_socket.Client.LocalEndPoint!).Port;

    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync();
        _socket.Dispose();
        await _echoing.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        _stop.Dispose();
    }

    private async Task EchoAsync()
    {
        while (!_stop.IsCancellationRequested)
        {
            var received = await _socket.ReceiveAsync(_stop.Token);
            await _socket.SendAsync(received.Buffer, received.RemoteEndPoint, _stop.Token);
        }
    }
}

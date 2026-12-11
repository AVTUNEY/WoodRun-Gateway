using System.Net;
using System.Net.Sockets;

namespace WoodRun.Plugins.Observability.Tests.Support;

internal sealed class ZipkinStreamEcho : IAsyncDisposable
{
    private const int BufferSize = 4096;

    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
    private readonly CancellationTokenSource _stop = new();
    private readonly Task _accepting;

    public ZipkinStreamEcho()
    {
        _listener.Start();
        _accepting = AcceptAsync();
    }

    public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;

    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync();
        _listener.Stop();
        await _accepting.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        _stop.Dispose();
    }

    private async Task AcceptAsync()
    {
        while (!_stop.IsCancellationRequested)
        {
            var client = await _listener.AcceptTcpClientAsync(_stop.Token);
            _ = EchoOnceAsync(client);
        }
    }

    private async Task EchoOnceAsync(TcpClient client)
    {
        using (client)
        {
            var stream = client.GetStream();
            var buffer = new byte[BufferSize];
            var read = await stream.ReadAsync(buffer, _stop.Token);
            await stream.WriteAsync(buffer.AsMemory(0, read), _stop.Token);
        }
    }
}

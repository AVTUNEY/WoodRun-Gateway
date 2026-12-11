using System.Net;
using System.Net.Sockets;

namespace WoodRun.EchoUpstream;

public sealed class UdpEchoServer : IAsyncDisposable
{
    private readonly UdpClient _socket = new(new IPEndPoint(IPAddress.Any, 0));
    private readonly CancellationTokenSource _stopping = new();
    private Task? _echoLoop;

    public int Port => ((IPEndPoint)_socket.Client.LocalEndPoint!).Port;

    public void Start() => _echoLoop = EchoLoopAsync(_stopping.Token);

    public async ValueTask DisposeAsync()
    {
        await _stopping.CancelAsync();
        _socket.Dispose();
        if (_echoLoop is not null)
        {
            await _echoLoop.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }

        _stopping.Dispose();
    }

    private async Task EchoLoopAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            var received = await _socket.ReceiveAsync(cancellationToken);
            await _socket.SendAsync(received.Buffer, received.RemoteEndPoint, cancellationToken);
        }
    }
}

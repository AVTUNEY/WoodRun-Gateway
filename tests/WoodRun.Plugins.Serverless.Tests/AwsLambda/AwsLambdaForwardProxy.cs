using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace WoodRun.Plugins.Serverless.Tests.AwsLambda;

internal sealed class AwsLambdaForwardProxy : IAsyncDisposable
{
    private const string Established = "HTTP/1.1 200 Connection Established\r\n\r\n";

    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
    private readonly CancellationTokenSource _stop = new();
    private readonly Task _accepting;

    public AwsLambdaForwardProxy()
    {
        _listener.Start();
        _accepting = AcceptAsync();
    }

    public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;

    public ConcurrentQueue<string> Targets { get; } = new();

    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync();
        _listener.Stop();
        await _accepting.ContinueWith(static _ => { }, TaskScheduler.Default);
        _stop.Dispose();
    }

    private async Task AcceptAsync()
    {
        while (!_stop.IsCancellationRequested)
        {
            var client = await _listener.AcceptTcpClientAsync(_stop.Token);
            _ = TunnelAsync(client);
        }
    }

    private async Task TunnelAsync(TcpClient client)
    {
        using (client)
        {
            var downstream = client.GetStream();
            var target = await ReadConnectTargetAsync(downstream);
            Targets.Enqueue(target);
            var separator = target.LastIndexOf(':');
            using var upstream = new TcpClient();
            await upstream.ConnectAsync(IPAddress.Loopback, int.Parse(target[(separator + 1)..], CultureInfo.InvariantCulture), _stop.Token);
            await downstream.WriteAsync(Encoding.ASCII.GetBytes(Established), _stop.Token);
            var stream = upstream.GetStream();
            await Task.WhenAny(downstream.CopyToAsync(stream, _stop.Token), stream.CopyToAsync(downstream, _stop.Token));
        }
    }

    private async Task<string> ReadConnectTargetAsync(NetworkStream stream)
    {
        var header = new StringBuilder();
        var buffer = new byte[1];
        while (!header.ToString().EndsWith("\r\n\r\n", StringComparison.Ordinal) && await stream.ReadAsync(buffer, _stop.Token) == 1)
        {
            header.Append((char)buffer[0]);
        }

        return header.ToString().Split(' ')[1];
    }
}

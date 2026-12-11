using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Channels;

namespace WoodRun.Plugins.Observability.Tests.Support;

internal sealed class StatsdTcpServer : IAsyncDisposable
{
    private const byte LineFeed = (byte)'\n';

    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
    private readonly Channel<string> _lines = Channel.CreateUnbounded<string>();
    private readonly CancellationTokenSource _stop = new();
    private readonly Task _accepting;

    public StatsdTcpServer()
    {
        _listener.Start();
        _accepting = AcceptAsync();
    }

    public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;

    public Task<string> NextAsync() => StatsdReceiver.NextAsync(_lines.Reader);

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
            _ = ReadLinesAsync(client);
        }
    }

    private async Task ReadLinesAsync(TcpClient client)
    {
        using (client)
        {
            try
            {
                await SplitLinesAsync(client.GetStream());
            }
            catch (Exception exception) when (exception is IOException or OperationCanceledException)
            {
                return;
            }
        }
    }

    private async Task SplitLinesAsync(Stream stream)
    {
        var pending = new List<byte>();
        var buffer = new byte[16384];
        int read;
        while ((read = await stream.ReadAsync(buffer, _stop.Token)) > 0)
        {
            for (var index = 0; index < read; index++)
            {
                var value = buffer[index];
                pending.Add(value);
                if (value == LineFeed)
                {
                    await _lines.Writer.WriteAsync(Encoding.UTF8.GetString([.. pending]), _stop.Token);
                    pending.Clear();
                }
            }
        }
    }
}

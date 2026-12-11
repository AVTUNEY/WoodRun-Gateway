using System.Net;
using System.Net.Sockets;
using System.Text;

namespace WoodRun.EchoUpstream;

public sealed class LogSinkServers : IAsyncDisposable
{
    public const string TcpSink = "tcp-log";
    public const string UdpSink = "udp-log";

    private readonly TcpListener _tcp = new(IPAddress.Any, 0);
    private readonly UdpClient _udp = new(new IPEndPoint(IPAddress.Any, 0));
    private readonly CancellationTokenSource _stopping = new();
    private readonly List<Task> _loops = [];

    public int TcpPort => ((IPEndPoint)_tcp.LocalEndpoint).Port;

    public int UdpPort => ((IPEndPoint)_udp.Client.LocalEndPoint!).Port;

    public void Start()
    {
        _tcp.Start();
        _loops.Add(AcceptAsync(_stopping.Token));
        _loops.Add(ReceiveAsync(_stopping.Token));
    }

    public async ValueTask DisposeAsync()
    {
        await _stopping.CancelAsync();
        _tcp.Stop();
        _udp.Dispose();
        foreach (var loop in _loops)
        {
            await loop.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }

        _stopping.Dispose();
    }

    private async Task AcceptAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            var client = await _tcp.AcceptTcpClientAsync(cancellationToken);
            _ = ReadLinesAsync(client, cancellationToken);
        }
    }

    private static async Task ReadLinesAsync(TcpClient client, CancellationToken cancellationToken)
    {
        using (client)
        {
            using var reader = new StreamReader(client.GetStream(), Encoding.UTF8);
            try
            {
                while (await reader.ReadLineAsync(cancellationToken) is { } line)
                {
                    LogSink.Add(TcpSink, new LogEntry(line, []));
                }
            }
            catch (Exception exception) when (exception is IOException or OperationCanceledException)
            {
                return;
            }
        }
    }

    private async Task ReceiveAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            var received = await _udp.ReceiveAsync(cancellationToken);
            LogSink.Add(UdpSink, SyslogFrame.Parse(Encoding.UTF8.GetString(received.Buffer)));
        }
    }
}

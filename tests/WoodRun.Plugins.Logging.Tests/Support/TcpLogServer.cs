using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Channels;

namespace WoodRun.Plugins.Logging.Tests.Support;

internal sealed class TcpLogServer : IAsyncDisposable
{
    private const byte LineFeed = (byte)'\n';

    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
    private readonly Channel<string> _lines = Channel.CreateUnbounded<string>();
    private readonly CancellationTokenSource _stop = new();
    private readonly X509Certificate2? _certificate;
    private readonly Task _accepting;

    public TcpLogServer(X509Certificate2? certificate = null)
    {
        _certificate = certificate;
        _listener.Start();
        _accepting = AcceptAsync();
    }

    public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;

    public string? ServerName { get; private set; }

    public Task<string> NextAsync() => LogReceiver.NextAsync(_lines.Reader);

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
                await using var stream = await OpenAsync(client);
                await SplitLinesAsync(stream);
            }
            catch (Exception exception) when (exception is IOException or OperationCanceledException or System.Security.Authentication.AuthenticationException)
            {
                return;
            }
        }
    }

    private async Task<Stream> OpenAsync(TcpClient client)
    {
        if (_certificate is null)
        {
            return client.GetStream();
        }

        var tls = new SslStream(client.GetStream());
        await tls.AuthenticateAsServerAsync(new SslServerAuthenticationOptions { ServerCertificate = _certificate }, _stop.Token);
        ServerName = tls.TargetHostName;
        return tls;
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

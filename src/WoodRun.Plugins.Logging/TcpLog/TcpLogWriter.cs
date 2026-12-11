using System.Net.Security;
using System.Net.Sockets;
using System.Text;
using System.Threading.Channels;
using Microsoft.Extensions.Logging;

namespace WoodRun.Plugins.Logging.TcpLog;

internal sealed class TcpLogWriter : IDisposable
{
    private const int Capacity = 10000;

    private readonly Channel<string> _lines = Channel.CreateBounded<string>(new BoundedChannelOptions(Capacity) { SingleReader = true, FullMode = BoundedChannelFullMode.DropOldest });
    private readonly TcpLogConfig _config;
    private readonly ILogger _logger;
    private TcpClient? _client;
    private Stream? _stream;

    public TcpLogWriter(TcpLogConfig config, ILogger logger)
    {
        _config = config;
        _logger = logger;
        _ = WriteLoopAsync();
    }

    public void Enqueue(string entry) => _lines.Writer.TryWrite(entry + "\n");

    public void Dispose()
    {
        _lines.Writer.TryComplete();
        Close();
    }

    private async Task WriteLoopAsync()
    {
        var keepalive = TimeSpan.FromMilliseconds(_config.Keepalive);
        while (true)
        {
            if (!await WaitForLinesAsync(keepalive))
            {
                return;
            }

            while (_lines.Reader.TryRead(out var line))
            {
                await WriteAsync(line);
            }
        }
    }

    private async Task<bool> WaitForLinesAsync(TimeSpan keepalive)
    {
        using var idle = new CancellationTokenSource(keepalive);
        try
        {
            return await _lines.Reader.WaitToReadAsync(idle.Token);
        }
        catch (OperationCanceledException)
        {
            Close();
            return await _lines.Reader.WaitToReadAsync();
        }
    }

    private async Task WriteAsync(string line)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromMilliseconds(_config.Timeout));
        try
        {
            var stream = _stream ?? await ConnectAsync(timeout.Token);
            await stream.WriteAsync(Encoding.UTF8.GetBytes(line), timeout.Token);
        }
        catch (Exception exception) when (exception is IOException or SocketException or OperationCanceledException or System.Security.Authentication.AuthenticationException)
        {
            Close();
            DeliveryLog.SendFailed(_logger, TcpLogSchema.Name, _config.Host, _config.Port, exception.Message);
        }
    }

    private async Task<Stream> ConnectAsync(CancellationToken cancellationToken)
    {
        _client = new TcpClient { NoDelay = true };
        await _client.ConnectAsync(_config.Host, _config.Port, cancellationToken);
        _stream = _client.GetStream();
        if (_config.Tls)
        {
            var secure = new SslStream(_stream, leaveInnerStreamOpen: false, static (_, certificate, _, _) => certificate is not null);
            await secure.AuthenticateAsClientAsync(new SslClientAuthenticationOptions { TargetHost = _config.TlsSni ?? "" }, cancellationToken);
            _stream = secure;
        }

        return _stream;
    }

    private void Close()
    {
        _stream?.Dispose();
        _client?.Dispose();
        _stream = null;
        _client = null;
    }
}

using System.Net;
using System.Net.Sockets;

namespace WoodRun.Plugins.Observability.Zipkin;

internal sealed class ZipkinConnector(TimeSpan connectTimeout, TimeSpan sendTimeout, TimeSpan readTimeout)
{
    private const double DefaultTimeoutMilliseconds = 60000;

    private static readonly TimeSpan _keepalive = TimeSpan.FromSeconds(60);

    public static HttpMessageInvoker Client(ZipkinConfig config) => Client(config.ConnectTimeout, config.SendTimeout, config.ReadTimeout);

    public static HttpMessageInvoker Client(double connect, double send, double read) => new(new SocketsHttpHandler
    {
        ConnectCallback = new ZipkinConnector(Timeout(connect), Timeout(send), Timeout(read)).ConnectAsync,
        PooledConnectionIdleTimeout = _keepalive,
        UseProxy = false,
        UseCookies = false,
        AllowAutoRedirect = false,
    });

    public static ZipkinConnector From(ZipkinConfig config) =>
        new(Timeout(config.ConnectTimeout), Timeout(config.SendTimeout), Timeout(config.ReadTimeout));

    public async ValueTask<Stream> ConnectAsync(SocketsHttpConnectionContext context, CancellationToken cancellationToken)
    {
        var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(connectTimeout);
        try
        {
            await socket.ConnectAsync(context.DnsEndPoint, deadline.Token);
            return new ZipkinTimeoutStream(new NetworkStream(socket, ownsSocket: true), sendTimeout, readTimeout);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            socket.Dispose();
            throw new TimeoutException();
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }

    private static TimeSpan Timeout(double milliseconds) =>
        TimeSpan.FromMilliseconds(milliseconds > 0 ? milliseconds : DefaultTimeoutMilliseconds);
}

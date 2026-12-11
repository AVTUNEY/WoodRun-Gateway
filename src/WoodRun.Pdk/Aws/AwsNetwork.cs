using System.Net;

namespace WoodRun.Pdk.Aws;

public sealed record AwsNetwork
{
    public static AwsNetwork Default { get; } = new();

    public Func<SocketsHttpConnectionContext, CancellationToken, ValueTask<Stream>>? Connect { get; init; }

    public HttpMessageInvoker CreateInvoker(bool verifyTls, double keepaliveMilliseconds, string? proxyUrl = null)
    {
        var handler = new SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            AutomaticDecompression = DecompressionMethods.None,
            UseCookies = false,
            PooledConnectionIdleTimeout = TimeSpan.FromMilliseconds(Math.Max(keepaliveMilliseconds, 1)),
            UseProxy = proxyUrl is not null,
            Proxy = proxyUrl is null ? null : new WebProxy(proxyUrl),
        };
        if (!verifyTls)
        {
            handler.SslOptions.RemoteCertificateValidationCallback = static (_, certificate, _, _) => certificate is not null;
        }

        if (Connect is { } connect)
        {
            handler.ConnectCallback = connect;
        }

        return new HttpMessageInvoker(handler);
    }
}

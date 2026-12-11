using System.Net;
using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.Connections;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.AspNetCore.Server.Kestrel.Https;

namespace WoodRun.Spikes.ConnectOverride.Echo;

internal sealed class EchoUpstreams(WebApplication app, IPEndPoint plainA, IPEndPoint plainB, IPEndPoint tls) : IAsyncDisposable
{
    public IPEndPoint PlainA => plainA;

    public IPEndPoint PlainB => plainB;

    public IPEndPoint Tls => tls;

    public static async Task<EchoUpstreams> StartAsync(X509Certificate2 certificate)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseKestrelHttpsConfiguration();
        builder.WebHost.ConfigureKestrel(kestrel => ConfigureListeners(kestrel, certificate));
        var app = builder.Build();
        app.Run(EchoEndpoints.HandleAsync);
        await app.StartAsync();
        var plain = app.Urls.Where(static url => url.StartsWith("http://", StringComparison.Ordinal)).Select(ToEndPoint).ToList();
        var secure = app.Urls.Where(static url => url.StartsWith("https://", StringComparison.Ordinal)).Select(ToEndPoint).Single();
        return new EchoUpstreams(app, plain[0], plain[1], secure);
    }

    public ValueTask DisposeAsync() => app.DisposeAsync();

    private static void ConfigureListeners(KestrelServerOptions kestrel, X509Certificate2 certificate)
    {
        kestrel.Limits.MaxRequestBodySize = null;
        kestrel.Listen(IPAddress.Loopback, 0);
        kestrel.Listen(IPAddress.Loopback, 0);
        kestrel.Listen(IPAddress.Loopback, 0, listen =>
        {
            listen.Protocols = HttpProtocols.Http1AndHttp2;
            listen.UseHttps(new HttpsConnectionAdapterOptions
            {
                ServerCertificateSelector = (connection, name) => SelectCertificate(connection, name, certificate),
            });
        });
    }

    private static X509Certificate2 SelectCertificate(ConnectionContext? connection, string? serverName, X509Certificate2 certificate)
    {
        connection?.Items[EchoHeaders.SniItemKey] = serverName ?? string.Empty;
        return certificate;
    }

    private static IPEndPoint ToEndPoint(string url)
    {
        var uri = new Uri(url);
        return new IPEndPoint(IPAddress.Parse(uri.Host), uri.Port);
    }
}

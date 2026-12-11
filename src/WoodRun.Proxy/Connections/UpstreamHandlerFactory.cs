using System.Net;
using System.Net.Security;

namespace WoodRun.Proxy.Connections;

internal static class UpstreamHandlerFactory
{
    public static SocketsHttpHandler Create()
    {
        var evidence = new TlsHandshakeEvidence();
        var filter = new UpstreamTlsPolicyFilter(evidence);
        return new SocketsHttpHandler
        {
            UseProxy = false,
            AllowAutoRedirect = false,
            AutomaticDecompression = DecompressionMethods.None,
            UseCookies = false,
            EnableMultipleHttp2Connections = true,
            ActivityHeadersPropagator = null,
            ConnectCallback = UpstreamConnector.ConnectAsync,
            PlaintextStreamFilter = filter.FilterAsync,
            SslOptions = new SslClientAuthenticationOptions { RemoteCertificateValidationCallback = evidence.Record },
        };
    }
}

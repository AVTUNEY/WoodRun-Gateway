using System.Net;
using System.Net.Security;

namespace WoodRun.Spikes.ConnectOverride.Upstream;

internal static class SharedHandlerFactory
{
    public static SocketsHttpHandler Create(UpstreamConnector connector, TlsHandshakeEvidence evidence, UpstreamTlsPolicyFilter policyFilter) => new()
    {
        UseProxy = false,
        AllowAutoRedirect = false,
        AutomaticDecompression = DecompressionMethods.None,
        UseCookies = false,
        EnableMultipleHttp2Connections = true,
        ActivityHeadersPropagator = null,
        ConnectCallback = connector.ConnectAsync,
        PlaintextStreamFilter = policyFilter.FilterAsync,
        SslOptions = new SslClientAuthenticationOptions { RemoteCertificateValidationCallback = evidence.Record },
    };
}

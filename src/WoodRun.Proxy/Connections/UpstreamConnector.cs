using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;

namespace WoodRun.Proxy.Connections;

internal static class UpstreamConnector
{
    public static async ValueTask<Stream> ConnectAsync(SocketsHttpConnectionContext context, CancellationToken cancellationToken)
    {
        var plan = UpstreamPlan.From(context.InitialRequestMessage);
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(plan.ConnectTimeout);
        try
        {
            var transport = await OpenTransportAsync(plan, deadline.Token);
            return plan is { TlsInConnectCallback: true, Tls: not null }
                ? await AuthenticateAsync(transport, plan.Tls, deadline.Token)
                : transport;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new UpstreamTimeoutException(UpstreamTimeoutKind.Connect, plan.ConnectTimeout);
        }
    }

    private static async Task<Stream> OpenTransportAsync(UpstreamPlan plan, CancellationToken cancellationToken)
    {
        var socket = new Socket(plan.Endpoint.AddressFamily, SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
        try
        {
            await socket.ConnectAsync(plan.Endpoint, cancellationToken);
            return new WriteTimeoutStream(new NetworkStream(socket, ownsSocket: true), plan.WriteTimeout);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }

    private static async Task<Stream> AuthenticateAsync(Stream transport, UpstreamTls tls, CancellationToken cancellationToken)
    {
        var sslStream = new SslStream(transport, leaveInnerStreamOpen: false);
        try
        {
            await sslStream.AuthenticateAsClientAsync(CreateTlsOptions(tls), cancellationToken);
            return sslStream;
        }
        catch
        {
            await sslStream.DisposeAsync();
            throw;
        }
    }

    private static SslClientAuthenticationOptions CreateTlsOptions(UpstreamTls tls) => new()
    {
        TargetHost = tls.VerifyName,
        ApplicationProtocols = [tls.Http2 ? SslApplicationProtocol.Http2 : SslApplicationProtocol.Http11],
        ClientCertificates = tls.ClientCertificate is { } client ? [client] : null,
        CertificateChainPolicy = tls is { Verify: true, Authorities: { Count: > 0 } authorities } ? CustomTrust(authorities) : null,
        RemoteCertificateValidationCallback = tls.Verify ? (tls.VerifyDepth is { } depth ? (_, _, chain, errors) => WithinDepth(chain, errors, depth) : null) : AcceptAnyCertificate,
    };

    private static X509ChainPolicy CustomTrust(X509Certificate2Collection authorities)
    {
        var policy = new X509ChainPolicy { TrustMode = X509ChainTrustMode.CustomRootTrust, RevocationMode = X509RevocationMode.NoCheck };
        policy.CustomTrustStore.AddRange(authorities);
        return policy;
    }

    private static bool WithinDepth(X509Chain? chain, SslPolicyErrors errors, int depth) =>
        errors == SslPolicyErrors.None && chain is not null && chain.ChainElements.Count - 1 <= depth;

    private static bool AcceptAnyCertificate(object sender, X509Certificate? certificate, X509Chain? chain, SslPolicyErrors errors) =>
        certificate is not null;
}

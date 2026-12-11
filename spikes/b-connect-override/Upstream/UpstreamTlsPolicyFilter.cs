using System.Net.Security;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;

namespace WoodRun.Spikes.ConnectOverride.Upstream;

internal sealed class UpstreamTlsPolicyFilter(TlsHandshakeEvidence evidence, X509Certificate2 trustedRoot)
{
    public ValueTask<Stream> FilterAsync(SocketsHttpPlaintextStreamFilterContext context, CancellationToken cancellationToken)
    {
        var plan = UpstreamPlan.From(context.InitialRequestMessage);
        var stream = context.PlaintextStream;
        if (plan.TlsInConnectCallback || plan.Tls is not { Verify: true })
        {
            return ValueTask.FromResult(stream);
        }

        return stream is SslStream sslStream && IsTrusted(sslStream)
            ? ValueTask.FromResult(stream)
            : throw new AuthenticationException("upstream certificate rejected by per-request TLS policy");
    }

    private bool IsTrusted(SslStream sslStream)
    {
        if (sslStream.RemoteCertificate is not X509Certificate2 certificate || !certificate.MatchesHostname(sslStream.TargetHostName))
        {
            return false;
        }

        using var chain = new X509Chain { ChainPolicy = TrustPolicy.Create(trustedRoot) };
        chain.ChainPolicy.ExtraStore.AddRange(evidence.IntermediatesFor(sslStream));
        return chain.Build(certificate);
    }
}

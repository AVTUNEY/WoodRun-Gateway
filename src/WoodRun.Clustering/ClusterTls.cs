using System.Net.Security;
using System.Security.Cryptography.X509Certificates;

namespace WoodRun.Clustering;

public sealed class ClusterTls(string mode, X509Certificate2 certificate, X509Certificate2Collection? authorities, string? serverName)
{
    public const string SharedMode = "shared";
    public const string PkiMode = "pki";

    public X509Certificate2 Certificate { get; } = certificate;

    public bool AcceptsDataPlane(X509Certificate? peer) => peer is not null && Accepts(new X509Certificate2(peer), null);

    public bool AcceptsControlPlane(X509Certificate? peer, string controlPlaneHost) =>
        peer is not null && Accepts(new X509Certificate2(peer), serverName ?? controlPlaneHost);

    private bool Accepts(X509Certificate2 peer, string? expectedName)
    {
        if (mode != PkiMode)
        {
            return peer.RawData.AsSpan().SequenceEqual(Certificate.RawData);
        }

        using var chain = new X509Chain();
        chain.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
        chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
        chain.ChainPolicy.CustomTrustStore.AddRange(authorities ?? []);
        return chain.Build(peer) && (expectedName is null || peer.MatchesHostname(expectedName));
    }

    public RemoteCertificateValidationCallback ControlPlaneValidator(string controlPlaneHost) =>
        (_, peer, _, _) => AcceptsControlPlane(peer, controlPlaneHost);
}

using System.Security.Cryptography.X509Certificates;

namespace WoodRun.Spikes.ConnectOverride.Upstream;

internal static class TrustPolicy
{
    public static X509ChainPolicy Create(X509Certificate2 trustedRoot) => new()
    {
        TrustMode = X509ChainTrustMode.CustomRootTrust,
        RevocationMode = X509RevocationMode.NoCheck,
        CustomTrustStore = { trustedRoot },
    };
}

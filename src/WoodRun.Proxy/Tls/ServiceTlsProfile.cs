using System.Security.Cryptography.X509Certificates;

namespace WoodRun.Proxy.Tls;

public sealed record ServiceTlsProfile(X509Certificate2? ClientCertificate, X509Certificate2Collection? Authorities, int? VerifyDepth, string Identity)
{
    public static ServiceTlsProfile None { get; } = new(null, null, null, "");
}

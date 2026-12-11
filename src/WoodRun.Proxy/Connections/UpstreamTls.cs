using System.Security.Cryptography.X509Certificates;

namespace WoodRun.Proxy.Connections;

internal sealed record UpstreamTls(string? ServerName, string VerifyName, bool Verify, bool Http2)
{
    public X509Certificate2? ClientCertificate { get; init; }

    public X509Certificate2Collection? Authorities { get; init; }

    public int? VerifyDepth { get; init; }

    public string Identity { get; init; } = "";
}

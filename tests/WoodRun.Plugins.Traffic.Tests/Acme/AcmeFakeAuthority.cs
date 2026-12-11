using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace WoodRun.Plugins.Traffic.Tests.Acme;

internal sealed class AcmeFakeAuthority : IDisposable
{
    public const string RootName = "WoodRun Fake Root";
    public const string AlternateRootName = "WoodRun Fake Alternate Root";

    private readonly X509Certificate2 _root = CreateRoot(RootName);
    private readonly X509Certificate2 _alternateRoot = CreateRoot(AlternateRootName);

    public X509Certificate2Collection Roots => [_root, _alternateRoot];

    public TimeSpan Lifetime { get; set; } = TimeSpan.FromDays(90);

    public (string Chain, string AlternateChain) Issue(byte[] csr)
    {
        var request = CertificateRequest.LoadSigningRequest(csr, HashAlgorithmName.SHA256, CertificateRequestLoadOptions.UnsafeLoadCertificateExtensions);
        var notBefore = DateTimeOffset.UtcNow.AddMinutes(-5);
        var notAfter = DateTimeOffset.UtcNow.Add(Lifetime);
        return (Chain(request, _root, notBefore, notAfter), Chain(request, _alternateRoot, notBefore, notAfter));
    }

    public void Dispose()
    {
        _root.Dispose();
        _alternateRoot.Dispose();
    }

    private static string Chain(CertificateRequest request, X509Certificate2 issuer, DateTimeOffset notBefore, DateTimeOffset notAfter)
    {
        var serial = RandomNumberGenerator.GetBytes(16);
        serial[0] &= 0x7f;
        using var leaf = request.Create(issuer.SubjectName, X509SignatureGenerator.CreateForRSA(issuer.GetRSAPrivateKey()!, RSASignaturePadding.Pkcs1), notBefore, notAfter, serial);
        return new StringBuilder().AppendLine(leaf.ExportCertificatePem()).AppendLine(issuer.ExportCertificatePem()).ToString();
    }

    private static X509Certificate2 CreateRoot(string commonName)
    {
        using var key = RSA.Create(2048);
        var request = new CertificateRequest("CN=" + commonName, key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, false, 0, true));
        return request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddYears(1));
    }
}

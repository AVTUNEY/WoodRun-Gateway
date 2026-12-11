using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace WoodRun.Plugins.Traffic.Tests.Acme;

internal static class AcmeCertificates
{
    public static (string Key, string Cert) NewCertKeyPair(DateTimeOffset? expire = null)
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var request = new CertificateRequest("CN=acme.test", key, HashAlgorithmName.SHA256);
        var notAfter = expire ?? DateTimeOffset.UtcNow.AddDays(30);
        using var certificate = request.CreateSelfSigned(notAfter.AddDays(-1), notAfter);
        return (key.ExportPkcs8PrivateKeyPem(), certificate.ExportCertificatePem());
    }

    public static (string Public, string Private) RsaPemPair()
    {
        using var rsa = RSA.Create(2048);
        return (rsa.ExportSubjectPublicKeyInfoPem(), rsa.ExportPkcs8PrivateKeyPem());
    }
}

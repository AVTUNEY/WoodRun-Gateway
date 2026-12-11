using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace WoodRun.Schema.Tests.Typedefs;

internal static class TestKeys
{
    public static (string Certificate, string Key) RsaCertificate(bool isAuthority = false, int validDays = 365)
    {
        using var key = RSA.Create(2048);
        var request = new CertificateRequest("CN=localhost", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        return SelfSign(request, isAuthority, validDays, key.ExportPkcs8PrivateKeyPem());
    }

    public static (string Certificate, string Key) EcCertificate()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var request = new CertificateRequest("CN=localhost", key, HashAlgorithmName.SHA256);
        return SelfSign(request, isAuthority: false, validDays: 365, key.ExportPkcs8PrivateKeyPem());
    }

    public static (string PublicKey, string PrivateKey) EcKeyPair()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        return (key.ExportSubjectPublicKeyInfoPem(), key.ExportPkcs8PrivateKeyPem());
    }

    public static (string PublicKey, string PrivateKey) RsaKeyPair()
    {
        using var key = RSA.Create(2048);
        return (key.ExportSubjectPublicKeyInfoPem(), key.ExportPkcs8PrivateKeyPem());
    }

    private static (string Certificate, string Key) SelfSign(CertificateRequest request, bool isAuthority, int validDays, string keyPem)
    {
        if (isAuthority)
        {
            request.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, false, 0, true));
        }

        var now = DateTimeOffset.UtcNow;
        using var certificate = request.CreateSelfSigned(now.AddDays(-2), now.AddDays(validDays));
        return (certificate.ExportCertificatePem(), keyPem);
    }
}

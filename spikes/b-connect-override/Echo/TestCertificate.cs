using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace WoodRun.Spikes.ConnectOverride.Echo;

internal static class TestCertificate
{
    private const int KeySize = 2048;
    private const string ServerAuthenticationOid = "1.3.6.1.5.5.7.3.1";
    private static readonly TimeSpan _validityBackdate = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan _validity = TimeSpan.FromDays(1);

    public static X509Certificate2 Create(IReadOnlyList<string> dnsNames)
    {
        using var key = RSA.Create(KeySize);
        var request = new CertificateRequest($"CN={dnsNames[0]}", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        request.CertificateExtensions.Add(BuildSubjectAlternativeNames(dnsNames));
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
        request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyEncipherment, true));
        request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension([new Oid(ServerAuthenticationOid)], false));
        var now = TimeProvider.System.GetUtcNow();
        using var ephemeral = request.CreateSelfSigned(now - _validityBackdate, now + _validity);
        return X509CertificateLoader.LoadPkcs12(ephemeral.Export(X509ContentType.Pkcs12), null);
    }

    private static X509Extension BuildSubjectAlternativeNames(IReadOnlyList<string> dnsNames)
    {
        var builder = new SubjectAlternativeNameBuilder();
        foreach (var name in dnsNames)
        {
            builder.AddDnsName(name);
        }

        return builder.Build();
    }
}

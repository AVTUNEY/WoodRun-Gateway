using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace WoodRun.Plugins.Traffic.Acme;

internal static class AcmeCsr
{
    public static (byte[]? Der, string? Error) Create(AsymmetricAlgorithm key, IReadOnlyList<string> domains)
    {
        var subject = new X500DistinguishedNameBuilder();
        subject.AddCommonName(domains[0]);
        var request = key switch
        {
            RSA rsa => new CertificateRequest(subject.Build(), rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1),
            ECDsa ecdsa => new CertificateRequest(subject.Build(), ecdsa, HashAlgorithmName.SHA256),
            _ => null,
        };
        if (request is null)
        {
            return (null, "failed to set_pubkey: unsupported key type");
        }

        var names = new SubjectAlternativeNameBuilder();
        foreach (var domain in domains)
        {
            names.AddDnsName(domain);
        }

        request.CertificateExtensions.Add(names.Build());
        try
        {
            return (request.CreateSigningRequest(), null);
        }
        catch (CryptographicException exception)
        {
            return (null, "failed to sign: " + exception.Message);
        }
    }
}

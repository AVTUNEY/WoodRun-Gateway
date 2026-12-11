using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace WoodRun.Schema.Typedefs.Crypto;

internal static class CertificateInspector
{
    public static bool MatchesKey(string certificate, string key)
    {
        using var loaded = PemCertificateLoader.Load(certificate);
        var keyInfo = PemKeyLoader.LoadPublicKeyInfo(key, KeyKinds.Any);
        return loaded is not null && keyInfo is not null && loaded.PublicKey.ExportSubjectPublicKeyInfo().SequenceEqual(keyInfo);
    }

    public static string? KeyAlgorithm(string certificate)
    {
        using var loaded = PemCertificateLoader.Load(certificate);
        return loaded?.PublicKey.Oid.Value;
    }

    public static bool IsExpired(string certificate, DateTimeOffset now)
    {
        using var loaded = PemCertificateLoader.Load(certificate);
        return loaded is not null && new DateTimeOffset(loaded.NotAfter.ToUniversalTime()).ToUnixTimeSeconds() < now.ToUnixTimeSeconds();
    }

    public static bool IsCertificateAuthority(string certificate)
    {
        using var loaded = PemCertificateLoader.Load(certificate);
        return loaded?.Extensions.OfType<X509BasicConstraintsExtension>()
            .Any(static constraints => constraints.CertificateAuthority) == true;
    }

    public static string? Sha256Digest(string certificate)
    {
        using var loaded = PemCertificateLoader.Load(certificate);
        return loaded is null ? null : Convert.ToHexStringLower(SHA256.HashData(loaded.RawData));
    }
}

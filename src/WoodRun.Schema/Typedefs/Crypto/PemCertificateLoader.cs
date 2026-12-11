using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace WoodRun.Schema.Typedefs.Crypto;

internal static class PemCertificateLoader
{
    private const string CertificateLabel = "CERTIFICATE";

    public static X509Certificate2? Load(string pem)
    {
        if (!HasCertificateBlock(pem))
        {
            return null;
        }

        try
        {
            return X509Certificate2.CreateFromPem(pem);
        }
        catch (CryptographicException)
        {
            return null;
        }
    }

    public static bool HasCertificateBlock(string pem)
    {
        var remaining = pem.AsSpan();
        while (PemEncoding.TryFind(remaining, out var fields))
        {
            if (remaining[fields.Label].SequenceEqual(CertificateLabel))
            {
                return true;
            }

            remaining = remaining[fields.Location.End..];
        }

        return false;
    }
}

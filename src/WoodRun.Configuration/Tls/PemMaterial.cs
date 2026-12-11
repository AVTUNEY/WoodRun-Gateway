using System.Formats.Asn1;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace WoodRun.Configuration.Tls;

internal static class PemMaterial
{
    private const string PemMarker = "-----BEGIN";
    private const string GenericPrivateKeyLabel = "PRIVATE KEY";
    private const string GenericPublicKeyLabel = "PUBLIC KEY";
    private const string DhParametersLabel = "DH PARAMETERS";
    private const string X942DhParametersLabel = "X9.42 DH PARAMETERS";

    public static bool IsCertificate(string text)
    {
        try
        {
            using var certificate = X509CertificateLoader.LoadCertificate(Base64Text.ToBytes(text));
            return true;
        }
        catch (CryptographicException)
        {
            return false;
        }
    }

    public static bool IsKey(string text) =>
        text.Contains(PemMarker, StringComparison.Ordinal) ? IsPemKey(text) : IsDerKey(Base64Text.ToBytes(text));

    public static bool IsDhParameters(string text)
    {
        if (!text.Contains(PemMarker, StringComparison.Ordinal))
        {
            return IsSequenceOfIntegers(Base64Text.ToBytes(text));
        }

        if (!PemEncoding.TryFind(text, out var fields))
        {
            return false;
        }

        var label = text[fields.Label];
        return label is DhParametersLabel or X942DhParametersLabel && IsSequenceOfIntegers(DecodePemData(text, fields));
    }

    private static bool IsPemKey(string text)
    {
        if (TryImport(text, static (pem, rsa) => rsa.ImportFromPem(pem), RSA.Create)
            || TryImport(text, static (pem, ecdsa) => ecdsa.ImportFromPem(pem), ECDsa.Create))
        {
            return true;
        }

        if (!PemEncoding.TryFind(text, out var fields))
        {
            return false;
        }

        var label = text[fields.Label];
        return label is GenericPrivateKeyLabel or GenericPublicKeyLabel && IsSequence(DecodePemData(text, fields));
    }

    private static bool IsDerKey(byte[] der) =>
        TryImport(der, static (data, rsa) => rsa.ImportPkcs8PrivateKey(data, out _), RSA.Create)
        || TryImport(der, static (data, rsa) => rsa.ImportRSAPrivateKey(data, out _), RSA.Create)
        || TryImport(der, static (data, rsa) => rsa.ImportSubjectPublicKeyInfo(data, out _), RSA.Create)
        || TryImport(der, static (data, ecdsa) => ecdsa.ImportPkcs8PrivateKey(data, out _), ECDsa.Create)
        || TryImport(der, static (data, ecdsa) => ecdsa.ImportECPrivateKey(data, out _), ECDsa.Create)
        || TryImport(der, static (data, ecdsa) => ecdsa.ImportSubjectPublicKeyInfo(data, out _), ECDsa.Create);

    private static bool TryImport<TInput, TAlgorithm>(TInput input, Action<TInput, TAlgorithm> import, Func<TAlgorithm> create)
        where TAlgorithm : AsymmetricAlgorithm
    {
        using var algorithm = create();
        try
        {
            import(input, algorithm);
            return true;
        }
        catch (CryptographicException)
        {
            return false;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    private static byte[] DecodePemData(string text, PemFields fields)
    {
        var data = new byte[fields.DecodedDataLength];
        return Convert.TryFromBase64Chars(text.AsSpan()[fields.Base64Data], data, out var written) ? data[..written] : [];
    }

    private static bool IsSequence(byte[] der)
    {
        try
        {
            var reader = new AsnReader(der, AsnEncodingRules.DER);
            reader.ReadSequence();
            return !reader.HasData;
        }
        catch (AsnContentException)
        {
            return false;
        }
    }

    private static bool IsSequenceOfIntegers(byte[] der)
    {
        try
        {
            var reader = new AsnReader(der, AsnEncodingRules.DER);
            var sequence = reader.ReadSequence();
            sequence.ReadInteger();
            sequence.ReadInteger();
            return !reader.HasData;
        }
        catch (AsnContentException)
        {
            return false;
        }
    }
}

using System.Security.Cryptography;

namespace WoodRun.Plugins.Auth.Jwt;

internal static class JwtKeys
{
    private const string PublicKeyLabel = "PUBLIC KEY";
    private const int Ed25519KeyLength = 32;

    private static readonly byte[] _ed25519Prefix = [0x30, 0x2a, 0x30, 0x05, 0x06, 0x03, 0x2b, 0x65, 0x70, 0x03, 0x21, 0x00];

    public static bool IsValid(string pem)
    {
        using var rsa = Rsa(pem);
        using var ecdsa = rsa is null ? Ecdsa(pem) : null;
        return rsa is not null || ecdsa is not null || Ed25519(pem) is not null;
    }

    public static RSA? Rsa(string pem) => Import(RSA.Create(), pem);

    public static ECDsa? Ecdsa(string pem) => Import(ECDsa.Create(), pem);

    public static byte[]? Ed25519(string pem)
    {
        if (!PemEncoding.TryFind(pem, out var fields) || pem[fields.Label] != PublicKeyLabel)
        {
            return null;
        }

        var der = Convert.FromBase64String(pem[fields.Base64Data].ToString());
        return der.Length == _ed25519Prefix.Length + Ed25519KeyLength && der.AsSpan(0, _ed25519Prefix.Length).SequenceEqual(_ed25519Prefix)
            ? der[_ed25519Prefix.Length..]
            : null;
    }

    private static T? Import<T>(T algorithm, string pem)
        where T : AsymmetricAlgorithm
    {
        try
        {
            algorithm.ImportFromPem(pem);
            return algorithm;
        }
        catch (Exception exception) when (exception is ArgumentException or CryptographicException)
        {
            algorithm.Dispose();
            return null;
        }
    }
}

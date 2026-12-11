using System.Security.Cryptography;
using System.Text;

namespace WoodRun.Plugins.Auth.OAuth2;

internal static class OAuth2Secret
{
    public const string Prefix = "$pbkdf2-sha512$i=10000,l=32";

    private const string Pbkdf2Id = "$pbkdf2";
    private const string DefaultDigest = "sha512";
    private const int DefaultIterations = 10000;
    private const int DefaultHashLength = 32;
    private const int SaltLength = 16;

    public static string Hash(string secret, byte[]? salt = null) =>
        Derive(secret, salt ?? RandomNumberGenerator.GetBytes(SaltLength), DefaultDigest, DefaultIterations, DefaultHashLength)!;

    public static bool Verify(string? secret, string? hash)
    {
        if (secret is null || hash is null || !hash.StartsWith(Pbkdf2Id, StringComparison.Ordinal))
        {
            return false;
        }

        if (OAuth2PhcString.Parse(hash) is not { } phc)
        {
            return false;
        }

        var length = phc.HashLength ?? phc.Hash?.Length;
        var calculated = Derive(secret, phc.Salt ?? RandomNumberGenerator.GetBytes(SaltLength), phc.Digest, phc.Iterations ?? DefaultIterations, length ?? DefaultHashLength);
        return calculated is not null && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(calculated), Encoding.UTF8.GetBytes(hash));
    }

    public static bool NeedsRehash(string? hash) => hash is null || !hash.StartsWith(Prefix, StringComparison.Ordinal);

    private static string? Derive(string secret, byte[] salt, string digest, int iterations, int length)
    {
        if (Algorithm(digest) is not { } algorithm || iterations <= 0 || length <= 0)
        {
            return null;
        }

        var derived = Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(secret), salt, iterations, algorithm, length);
        return $"{Prefix}${OAuth2Base64.Encode(salt)}${OAuth2Base64.Encode(derived)}";
    }

    private static HashAlgorithmName? Algorithm(string digest) => digest.ToUpperInvariant() switch
    {
        "SHA1" => HashAlgorithmName.SHA1,
        "SHA256" => HashAlgorithmName.SHA256,
        "SHA384" => HashAlgorithmName.SHA384,
        "SHA512" => HashAlgorithmName.SHA512,
        _ => null,
    };
}

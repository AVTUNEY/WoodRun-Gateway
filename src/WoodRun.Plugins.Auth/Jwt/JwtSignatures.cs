using System.Security.Cryptography;
using System.Text;

namespace WoodRun.Plugins.Auth.Jwt;

internal static class JwtSignatures
{
    public static bool IsSupported(string algorithm) => JwtSecretsSchema.Algorithms.Contains(algorithm);

    public static bool Verify(JwtToken token, JwtSecret secret, byte[] key)
    {
        var data = Encoding.UTF8.GetBytes(token.SignedPart);
        var signature = token.Signature;
        return token.Algorithm switch
        {
            "HS256" => CryptographicOperations.FixedTimeEquals(HMACSHA256.HashData(key, data), signature),
            "HS384" => CryptographicOperations.FixedTimeEquals(HMACSHA384.HashData(key, data), signature),
            "HS512" => CryptographicOperations.FixedTimeEquals(HMACSHA512.HashData(key, data), signature),
            "RS256" => Rsa(secret).VerifyData(data, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1),
            "RS384" => Rsa(secret).VerifyData(data, signature, HashAlgorithmName.SHA384, RSASignaturePadding.Pkcs1),
            "RS512" => Rsa(secret).VerifyData(data, signature, HashAlgorithmName.SHA512, RSASignaturePadding.Pkcs1),
            "ES256" => Ecdsa(secret, signature, 64).VerifyData(data, signature, HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation),
            "ES384" => Ecdsa(secret, signature, 96).VerifyData(data, signature, HashAlgorithmName.SHA384, DSASignatureFormat.IeeeP1363FixedFieldConcatenation),
            "ES512" => Ecdsa(secret, signature, 132).VerifyData(data, signature, HashAlgorithmName.SHA512, DSASignatureFormat.IeeeP1363FixedFieldConcatenation),
            "PS256" => Pss(secret, signature).VerifyData(data, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pss),
            "PS384" => Pss(secret, signature).VerifyData(data, signature, HashAlgorithmName.SHA384, RSASignaturePadding.Pss),
            "PS512" => Pss(secret, signature).VerifyData(data, signature, HashAlgorithmName.SHA512, RSASignaturePadding.Pss),
            _ => Ed25519.Verify(secret.Ed25519Key ?? throw InvalidKey(), data, signature),
        };
    }

    private static RSA Rsa(JwtSecret secret) => secret.Rsa ?? throw InvalidKey();

    private static RSA Pss(JwtSecret secret, byte[] signature) =>
        signature.Length == 256 ? Rsa(secret) : throw new InvalidOperationException("Signature must be 256 bytes");

    private static ECDsa Ecdsa(JwtSecret secret, byte[] signature, int length)
    {
        var key = secret.Ecdsa ?? throw InvalidKey();
        return signature.Length == length ? key : throw new InvalidOperationException($"Signature must be {length} bytes.");
    }

    private static InvalidOperationException InvalidKey() => new("Consumer Public Key is Invalid");
}

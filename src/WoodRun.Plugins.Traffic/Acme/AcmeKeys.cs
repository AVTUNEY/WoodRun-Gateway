using System.Security.Cryptography;
using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Traffic.Acme;

internal static class AcmeKeys
{
    public const int AccountKeyBits = 4096;

    private const string RsaKeyType = "RSA";

    public static string CreateRsa(int bits)
    {
        using var rsa = RSA.Create(bits);
        return rsa.ExportPkcs8PrivateKeyPem();
    }

    public static string CreateEllipticCurve()
    {
        using var ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        return ecdsa.ExportPkcs8PrivateKeyPem();
    }

    public static AsymmetricAlgorithm? Load(string text)
    {
        if (text.TrimStart().StartsWith('{'))
        {
            return LoadRsaJwk(text);
        }

        foreach (var candidate in new Func<AsymmetricAlgorithm>[] { RSA.Create, ECDsa.Create })
        {
            var key = candidate();
            try
            {
                key.ImportFromPem(text);
                return key;
            }
            catch (Exception exception) when (exception is CryptographicException or ArgumentException)
            {
                key.Dispose();
            }
        }

        return null;
    }

    public static string Thumbprint(RSA key)
    {
        var parameters = key.ExportParameters(includePrivateParameters: false);
        var jwk = $$"""{"e":"{{AcmeBase64Url.Encode(parameters.Exponent)}}","kty":"RSA","n":"{{AcmeBase64Url.Encode(parameters.Modulus)}}"}""";
        return AcmeBase64Url.Encode(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(jwk)));
    }

    public static JsonObject Jwk(RSA key)
    {
        var parameters = key.ExportParameters(includePrivateParameters: false);
        return new JsonObject
        {
            ["e"] = AcmeBase64Url.Encode(parameters.Exponent),
            ["kty"] = RsaKeyType,
            ["n"] = AcmeBase64Url.Encode(parameters.Modulus),
        };
    }

    private static RSA? LoadRsaJwk(string text)
    {
        if (AcmeJson.TryParse(text) is not JsonObject jwk || AcmeJson.Text(jwk, "kty") != RsaKeyType)
        {
            return null;
        }

        var parameters = new RSAParameters
        {
            Modulus = Bytes(jwk, "n"),
            Exponent = Bytes(jwk, "e"),
            D = Bytes(jwk, "d"),
            P = Bytes(jwk, "p"),
            Q = Bytes(jwk, "q"),
            DP = Bytes(jwk, "dp"),
            DQ = Bytes(jwk, "dq"),
            InverseQ = Bytes(jwk, "qi"),
        };
        var rsa = RSA.Create();
        try
        {
            rsa.ImportParameters(parameters);
            return rsa;
        }
        catch (CryptographicException)
        {
            rsa.Dispose();
            return null;
        }
    }

    private static byte[]? Bytes(JsonObject jwk, string name) => AcmeBase64Url.Decode(AcmeJson.Text(jwk, name));
}

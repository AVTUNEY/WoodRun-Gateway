using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Traffic.Tests.Acme;

internal static class AcmeFakeJws
{
    public static JsonObject Header(JsonObject jws) => Decode(jws["protected"]!.GetValue<string>())!.AsObject();

    public static JsonNode? Payload(JsonObject jws)
    {
        var payload = jws["payload"]!.GetValue<string>();
        return payload.Length == 0 ? null : Decode(payload);
    }

    public static RSA ImportJwk(JsonNode jwk)
    {
        var rsa = RSA.Create();
        rsa.ImportParameters(new RSAParameters
        {
            Modulus = Base64Url.DecodeFromChars(jwk["n"]!.GetValue<string>()),
            Exponent = Base64Url.DecodeFromChars(jwk["e"]!.GetValue<string>()),
        });
        return rsa;
    }

    public static bool Verify(JsonObject jws, RSA key)
    {
        var signed = Encoding.ASCII.GetBytes(jws["protected"]!.GetValue<string>() + "." + jws["payload"]!.GetValue<string>());
        var signature = Base64Url.DecodeFromChars(jws["signature"]!.GetValue<string>());
        return key.VerifyData(signed, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
    }

    public static bool VerifyHmac(JsonObject jws, byte[] key)
    {
        var signed = Encoding.ASCII.GetBytes(jws["protected"]!.GetValue<string>() + "." + jws["payload"]!.GetValue<string>());
        return HMACSHA256.HashData(key, signed).AsSpan().SequenceEqual(Base64Url.DecodeFromChars(jws["signature"]!.GetValue<string>()));
    }

    public static string Thumbprint(JsonNode jwk)
    {
        var canonical = $$"""{"e":"{{jwk["e"]!.GetValue<string>()}}","kty":"RSA","n":"{{jwk["n"]!.GetValue<string>()}}"}""";
        return Base64Url.EncodeToString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)));
    }

    private static JsonNode? Decode(string part) => JsonNode.Parse(Base64Url.DecodeFromChars(part));
}

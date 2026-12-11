using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Traffic.Acme;

internal static class AcmeJws
{
    public static string Sign(RSA key, JsonObject header, JsonObject? payload)
    {
        var protectedPart = AcmeBase64Url.Encode(AcmeJson.Encode(header));
        var payloadPart = payload is null ? "" : AcmeBase64Url.Encode(AcmeJson.Encode(payload));
        var signature = key.SignData(Encoding.ASCII.GetBytes(protectedPart + "." + payloadPart), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        return AcmeJson.Encode(new JsonObject
        {
            ["protected"] = protectedPart,
            ["payload"] = payloadPart,
            ["signature"] = AcmeBase64Url.Encode(signature),
        });
    }

    public static JsonObject ExternalAccountBinding(byte[] hmacKey, string? kid, string url, JsonObject jwk)
    {
        var header = new JsonObject { ["alg"] = "HS256" };
        if (kid is not null)
        {
            header["kid"] = kid;
        }

        header["url"] = url;
        var protectedPart = AcmeBase64Url.Encode(AcmeJson.Encode(header));
        var payloadPart = AcmeBase64Url.Encode(AcmeJson.Encode(jwk));
        var signature = HMACSHA256.HashData(hmacKey, Encoding.ASCII.GetBytes(protectedPart + "." + payloadPart));
        return new JsonObject
        {
            ["protected"] = protectedPart,
            ["payload"] = payloadPart,
            ["signature"] = AcmeBase64Url.Encode(signature),
        };
    }
}

using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Schema.Lua;

namespace WoodRun.Schema.Typedefs.Crypto;

internal static class JwkKeyLoader
{
    private const string RsaKeyType = "RSA";
    private const string EllipticCurveKeyType = "EC";

    private static readonly Dictionary<string, ECCurve> _curves = new(StringComparer.Ordinal)
    {
        ["P-256"] = ECCurve.NamedCurves.nistP256,
        ["P-384"] = ECCurve.NamedCurves.nistP384,
        ["P-521"] = ECCurve.NamedCurves.nistP521,
    };

    public static bool CanLoad(string json)
    {
        try
        {
            return JsonNode.Parse(json) is JsonObject jwk && TryImport(jwk);
        }
        catch (Exception exception) when (exception is JsonException or FormatException or CryptographicException or ArgumentException)
        {
            return false;
        }
    }

    private static bool TryImport(JsonObject jwk) => Text(jwk, "kty") switch
    {
        RsaKeyType => ImportRsa(jwk),
        EllipticCurveKeyType => ImportEllipticCurve(jwk),
        _ => false,
    };

    private static bool ImportRsa(JsonObject jwk)
    {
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
        if (parameters.Modulus is null || parameters.Exponent is null)
        {
            return false;
        }

        using var rsa = RSA.Create();
        rsa.ImportParameters(parameters);
        return true;
    }

    private static bool ImportEllipticCurve(JsonObject jwk)
    {
        if (Text(jwk, "crv") is not { } name || !_curves.TryGetValue(name, out var curve))
        {
            return false;
        }

        var parameters = new ECParameters
        {
            Curve = curve,
            Q = new ECPoint { X = Bytes(jwk, "x"), Y = Bytes(jwk, "y") },
            D = Bytes(jwk, "d"),
        };
        using var key = ECDsa.Create();
        key.ImportParameters(parameters);
        return true;
    }

    private static string? Text(JsonObject jwk, string name) =>
        LuaValues.TryGetString(jwk[name], out var text) ? text : null;

    private static byte[]? Bytes(JsonObject jwk, string name) =>
        Text(jwk, name) is { } text ? Base64Url.DecodeFromChars(text) : null;
}

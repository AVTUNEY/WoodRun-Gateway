using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Auth.Jwt;

internal sealed record JwtToken(string Token, string SignedPart, JsonObject Header, JsonNode? Claims, byte[] Signature)
{
    public string Algorithm => Header["alg"]!.GetValue<string>();

    public static (JwtToken? Token, string? Error) Decode(string token)
    {
        var parts = token.Split('.', 3);
        if (parts.Length < 3)
        {
            return (null, "invalid JSON");
        }

        JsonNode? header;
        JsonNode? claims;
        try
        {
            header = Json(parts[0]);
            claims = Json(parts[1]);
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException)
        {
            return (null, "invalid JSON");
        }

        if (header is not JsonObject headerObject || headerObject["alg"] is not JsonValue alg
            || alg.GetValueKind() != JsonValueKind.String || !JwtSignatures.IsSupported(alg.GetValue<string>()))
        {
            return (null, "invalid alg");
        }

        if (claims is null)
        {
            return (null, "invalid claims");
        }

        return Base64Url.Decode(parts[2]) is { } signature
            ? (new JwtToken(token, parts[0] + "." + parts[1], headerObject, claims, signature), null)
            : (null, "invalid signature");
    }

    public JsonNode? Claim(string name) => Claims is JsonObject claims ? claims[name] : null;

    private static JsonNode? Json(string segment) =>
        Base64Url.Decode(segment) is { } bytes
            ? JsonNode.Parse(Encoding.UTF8.GetString(bytes))
            : throw new InvalidOperationException("invalid base64");
}

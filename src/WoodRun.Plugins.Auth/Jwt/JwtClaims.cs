using System.Text.Json;
using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Auth.Jwt;

internal static class JwtClaims
{
    public static JsonObject? Verify(JwtToken token, IReadOnlyList<string>? claimsToVerify, long now)
    {
        JsonObject? errors = null;
        foreach (var name in claimsToVerify ?? [])
        {
            var error = token.Claim(name) is JsonValue value && value.GetValueKind() == JsonValueKind.Number
                ? Check(name, value.GetValue<double>(), now)
                : "must be a number";
            if (error is not null)
            {
                Add(errors ??= [], name, error);
            }
        }

        return errors;
    }

    public static JsonObject? CheckMaximumExpiration(JwtToken token, double maximum, long now)
    {
        if (maximum <= 0)
        {
            return null;
        }

        var exp = token.Claim("exp");
        var expired = exp is not JsonValue value || value.GetValueKind() != JsonValueKind.Number || value.GetValue<double>() - now > maximum;
        return expired ? new JsonObject { ["exp"] = "exceeds maximum allowed expiration" } : null;
    }

    private static string? Check(string name, double value, long now) => name switch
    {
        "nbf" when value > now => "token not valid yet",
        "exp" when value <= now => "token expired",
        _ => null,
    };

    private static void Add(JsonObject errors, string name, string error)
    {
        if (errors[name] is null)
        {
            errors[name] = error;
            return;
        }

        if (errors[name] is not JsonArray list)
        {
            list = [errors[name]!.DeepClone()];
            errors[name] = list;
        }

        list.Add((JsonNode)JsonValue.Create(error));
    }
}

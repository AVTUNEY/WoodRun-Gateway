using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.Engine;
using WoodRun.Schema.Lua;
using WoodRun.Schema.Typedefs;
using WoodRun.Schema.Typedefs.Crypto;

namespace WoodRun.Schema.Entities.Keys;

internal static class KeyMaterialCheck
{
    private const string UndecodableJwk = "could not json decode jwk string";
    private const string KidMismatch = "kid in jwk.kid must be equal to keys.kid";
    private const string MissingPemKeys = "need to supply a PEM formatted public and/or private key.";
    private const string KidField = "kid";

    public static CheckResult Check(JsonObject entity)
    {
        if (LuaValues.TryGetString(entity["jwk"], out var jwk) && !VaultReferences.IsReference(jwk))
        {
            var jwkResult = CheckJwk(jwk, entity[KidField]);
            if (!jwkResult.IsValid)
            {
                return jwkResult;
            }
        }

        return entity["pem"] is JsonObject pem && !pem.ContainsKey("private_key") && !pem.ContainsKey("public_key")
            ? CheckResult.Fail(MissingPemKeys)
            : CheckResult.Ok;
    }

    private static CheckResult CheckJwk(string jwk, JsonNode? kid)
    {
        JsonNode? decoded;
        try
        {
            decoded = JsonNode.Parse(jwk);
        }
        catch (JsonException)
        {
            return CheckResult.Fail(UndecodableJwk);
        }

        if (decoded is not JsonObject json || !LuaValues.RawEquals(json[KidField], kid))
        {
            return CheckResult.Fail(KidMismatch);
        }

        if (CryptoValidators.FindJwkError(jwk) is { } error)
        {
            return CheckResult.Fail(error);
        }

        var errors = EntitySchema.Create(new SchemaDefinition { Fields = CryptoTypedefs.JwkFields }).Validate(json).Errors;
        return errors is null ? CheckResult.Ok : CheckResult.Fail(errors.ToErrorString());
    }
}

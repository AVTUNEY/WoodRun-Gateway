using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.EntityChecks;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Auth.Jwt;

internal static class JwtSecretsSchema
{
    public const string Name = "jwt_secrets";
    public const string KeyField = "key";

    private static readonly string[] _keyAlgorithms = ["RS256", "RS384", "RS512", "PS256", "PS384", "PS512", "EdDSA"];

    public static IReadOnlyList<string> Algorithms { get; } =
        ["HS256", "HS384", "HS512", "RS256", "RS384", "RS512", "ES256", "ES384", "ES512", "PS256", "PS384", "PS512", "EdDSA"];

    public static SchemaDefinition Definition { get; } = new()
    {
        Name = Name,
        PrimaryKey = ["id"],
        CacheKey = [KeyField],
        EndpointKey = KeyField,
        Workspaceable = true,
        AdminApiName = "jwts",
        AdminApiNestedName = "jwt",
        Fields =
        [
            CommonTypedefs.Uuid with { Name = "id" },
            CommonTypedefs.AutoTimestampSeconds with { Name = "created_at" },
            new FieldDefinition { Name = "consumer", Type = FieldType.Foreign, Reference = "consumers", Required = true, OnDelete = "cascade" },
            new FieldDefinition { Name = KeyField, Type = FieldType.String, Required = false, Unique = true, Auto = true },
            new FieldDefinition { Name = "secret", Type = FieldType.String, Auto = true },
            new FieldDefinition { Name = "rsa_public_key", Type = FieldType.String },
            new FieldDefinition { Name = "algorithm", Type = FieldType.String, Default = "HS256", OneOf = [.. Algorithms.Select(static algorithm => (Literal)algorithm)] },
            CommonTypedefs.Tags with { Name = "tags" },
        ],
        EntityChecks =
        [
            new ConditionalCheck
            {
                IfField = "algorithm",
                IfMatch = new FieldDefinition { MatchAny = new AnyPatternRule([.. _keyAlgorithms.Select(ExactPattern)]) },
                ThenField = "rsa_public_key",
                ThenMatch = new FieldDefinition { Required = true, CustomValidator = ValidateKey },
            },
        ],
    };

    private static LuaPattern ExactPattern(string algorithm) =>
        new($"^{algorithm}$", new Regex($"^{Regex.Escape(algorithm)}$", RegexOptions.CultureInvariant));

    private static CheckResult ValidateKey(JsonNode value) =>
        JwtKeys.IsValid(value.GetValue<string>()) ? CheckResult.Ok : CheckResult.Fail("invalid key");
}

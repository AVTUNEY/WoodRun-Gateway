using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Core.Tools;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Auth.OAuth2;

internal static class OAuth2CredentialsSchema
{
    public const string Name = "oauth2_credentials";
    public const string ClientIdField = "client_id";
    public const string ClientSecretField = "client_secret";
    public const string HashSecretField = "hash_secret";

    public static SchemaDefinition Definition { get; } = new()
    {
        Name = Name,
        PrimaryKey = ["id"],
        CacheKey = [ClientIdField],
        EndpointKey = ClientIdField,
        Workspaceable = true,
        AdminApiName = "oauth2",
        Fields =
        [
            CommonTypedefs.Uuid with { Name = "id" },
            CommonTypedefs.AutoTimestampSeconds with { Name = "created_at" },
            new FieldDefinition { Name = "consumer", Type = FieldType.Foreign, Reference = "consumers", Required = true, OnDelete = "cascade" },
            new FieldDefinition { Name = "name", Type = FieldType.String, Required = true },
            new FieldDefinition { Name = ClientIdField, Type = FieldType.String, Required = false, Unique = true, Auto = true },
            new FieldDefinition { Name = ClientSecretField, Type = FieldType.String, Required = false, Auto = true, Encrypted = true },
            new FieldDefinition { Name = HashSecretField, Type = FieldType.Boolean, Required = true, Default = false },
            new FieldDefinition
            {
                Name = "redirect_uris",
                Type = FieldType.Array,
                Required = false,
                Elements = new FieldDefinition { Type = FieldType.String, CustomValidator = ValidateUri },
            },
            CommonTypedefs.Tags with { Name = "tags" },
            new FieldDefinition { Name = "client_type", Type = FieldType.String, Required = true, Default = "confidential", OneOf = ["confidential", "public"] },
        ],
        Transformations =
        [
            new Transformation { Input = [HashSecretField], Needs = [ClientSecretField], OnWrite = HashSecret },
        ],
    };

    private static CheckResult ValidateUri(JsonNode uri)
    {
        var text = uri.GetValue<string>();
        var parsed = SocketUrl.Parse(text);
        if (parsed is not { Host: not null, Scheme: not null })
        {
            return CheckResult.Fail($"cannot parse '{text}'");
        }

        return parsed.Fragment is null ? CheckResult.Ok : CheckResult.Fail($"fragment not allowed in '{text}'");
    }

    private static TransformResult HashSecret(IReadOnlyList<JsonNode?> arguments)
    {
        if (arguments[0] is not JsonValue hash || hash.GetValueKind() != JsonValueKind.True)
        {
            return TransformResult.Ok([]);
        }

        var secret = arguments[1] is JsonValue value && value.TryGetValue<string>(out var text) ? text : "";
        return TransformResult.Ok(new JsonObject { [ClientSecretField] = OAuth2Secret.Hash(secret) });
    }
}

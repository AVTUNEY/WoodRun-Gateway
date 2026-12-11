using System.Text.Json.Nodes;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Auth.BasicAuth;

internal static class BasicAuthCredentialsSchema
{
    public const string Name = "basicauth_credentials";
    public const string UsernameField = "username";

    public static SchemaDefinition Definition { get; } = new()
    {
        Name = Name,
        PrimaryKey = ["id"],
        CacheKey = [UsernameField],
        EndpointKey = UsernameField,
        Workspaceable = true,
        AdminApiName = "basic-auths",
        AdminApiNestedName = "basic-auth",
        Fields =
        [
            CommonTypedefs.Uuid with { Name = "id" },
            CommonTypedefs.AutoTimestampSeconds with { Name = "created_at" },
            new FieldDefinition { Name = "consumer", Type = FieldType.Foreign, Reference = "consumers", Required = true, OnDelete = "cascade" },
            new FieldDefinition { Name = UsernameField, Type = FieldType.String, Required = true, Unique = true },
            new FieldDefinition { Name = "password", Type = FieldType.String, Required = true, Encrypted = true },
            CommonTypedefs.Tags with { Name = "tags" },
        ],
        Transformations =
        [
            new Transformation { Input = ["password"], Needs = ["consumer.id"], OnWrite = HashPassword },
        ],
    };

    private static TransformResult HashPassword(IReadOnlyList<JsonNode?> arguments)
    {
        var password = arguments[0]?.GetValue<string>();
        var consumerId = arguments[1]?.GetValue<string>() ?? "";
        return TransformResult.Ok(new JsonObject { ["password"] = BasicAuthPasswords.Hash(consumerId, password) });
    }
}

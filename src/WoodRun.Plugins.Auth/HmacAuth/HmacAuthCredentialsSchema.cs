using WoodRun.Schema.Definitions;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Auth.HmacAuth;

internal static class HmacAuthCredentialsSchema
{
    public const string Name = "hmacauth_credentials";
    public const string UsernameField = "username";
    public const string SecretField = "secret";

    public static SchemaDefinition Definition { get; } = new()
    {
        Name = Name,
        PrimaryKey = ["id"],
        EndpointKey = UsernameField,
        CacheKey = [UsernameField],
        Workspaceable = true,
        AdminApiName = "hmac-auths",
        AdminApiNestedName = "hmac-auth",
        Fields =
        [
            CommonTypedefs.Uuid with { Name = "id" },
            CommonTypedefs.AutoTimestampSeconds with { Name = "created_at" },
            new FieldDefinition { Name = "consumer", Type = FieldType.Foreign, Reference = "consumers", Required = true, OnDelete = "cascade" },
            new FieldDefinition { Name = UsernameField, Type = FieldType.String, Required = true, Unique = true },
            new FieldDefinition { Name = SecretField, Type = FieldType.String, Auto = true },
            CommonTypedefs.Tags with { Name = "tags" },
        ],
    };
}

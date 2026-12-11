using WoodRun.Schema.Definitions;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Auth.KeyAuth;

internal static class KeyAuthCredentialsSchema
{
    public const string Name = "keyauth_credentials";
    public const string KeyField = "key";

    public static SchemaDefinition Definition { get; } = new()
    {
        Name = Name,
        Ttl = true,
        PrimaryKey = ["id"],
        EndpointKey = KeyField,
        CacheKey = [KeyField],
        Workspaceable = true,
        AdminApiName = "key-auths",
        AdminApiNestedName = "key-auth",
        Fields =
        [
            CommonTypedefs.Uuid with { Name = "id" },
            CommonTypedefs.AutoTimestampSeconds with { Name = "created_at" },
            new FieldDefinition { Name = "consumer", Type = FieldType.Foreign, Reference = "consumers", Required = true, OnDelete = "cascade" },
            new FieldDefinition { Name = KeyField, Type = FieldType.String, Required = false, Unique = true, Auto = true },
            CommonTypedefs.Tags with { Name = "tags" },
        ],
    };
}

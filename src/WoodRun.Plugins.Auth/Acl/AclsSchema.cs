using WoodRun.Schema.Definitions;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Auth.Acl;

internal static class AclsSchema
{
    public const string Name = "acls";

    public static SchemaDefinition Definition { get; } = new()
    {
        Name = Name,
        PrimaryKey = ["id"],
        CacheKey = ["consumer", "group"],
        Workspaceable = true,
        Fields =
        [
            CommonTypedefs.Uuid with { Name = "id" },
            CommonTypedefs.AutoTimestampSeconds with { Name = "created_at" },
            new FieldDefinition { Name = "consumer", Type = FieldType.Foreign, Reference = "consumers", Required = true, OnDelete = "cascade" },
            new FieldDefinition { Name = "group", Type = FieldType.String, Required = true },
            CommonTypedefs.Tags with { Name = "tags" },
        ],
    };
}

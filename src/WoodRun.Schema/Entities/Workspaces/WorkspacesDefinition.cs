using WoodRun.Schema.Definitions;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Schema.Entities.Workspaces;

internal static class WorkspacesDefinition
{
    public const string Name = "workspaces";

    public static SchemaDefinition Definition { get; } = new()
    {
        Name = Name,
        PrimaryKey = ["id"],
        CacheKey = ["name"],
        EndpointKey = "name",
        GenerateAdminApi = false,
        Fields =
        [
            CommonTypedefs.Uuid with { Name = "id" },
            CommonTypedefs.Utf8Name with { Name = "name", Required = true, LenMin = 1, NotOneOf = CommonTypedefs.Literals(EntitySchemas.CoreEntityNames) },
            new FieldDefinition { Name = "comment", Type = FieldType.String },
            CommonTypedefs.AutoTimestampSeconds with { Name = "created_at" },
            CommonTypedefs.AutoTimestampSeconds with { Name = "updated_at" },
            new FieldDefinition { Name = "meta", Type = FieldType.Record, Fields = [] },
            new FieldDefinition { Name = "config", Type = FieldType.Record, Fields = [] },
        ],
    };
}

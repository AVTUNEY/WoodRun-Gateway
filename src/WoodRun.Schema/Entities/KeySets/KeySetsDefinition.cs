using WoodRun.Schema.Definitions;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Schema.Entities.KeySets;

internal static class KeySetsDefinition
{
    public const string Name = "key_sets";

    public static SchemaDefinition Definition { get; } = new()
    {
        Name = Name,
        PrimaryKey = ["id"],
        EndpointKey = "name",
        AdminApiName = "key-sets",
        Workspaceable = true,
        Fields =
        [
            CommonTypedefs.Uuid with { Name = "id" },
            new FieldDefinition { Name = "name", Type = FieldType.String, Required = false, Unique = true, Description = "The name to associate with the given Key Set." },
            CommonTypedefs.Tags with { Name = "tags" },
            CommonTypedefs.AutoTimestampSeconds with { Name = "created_at" },
            CommonTypedefs.AutoTimestampSeconds with { Name = "updated_at" },
        ],
    };
}

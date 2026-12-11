using WoodRun.Schema.Definitions;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Schema.Entities.Tags;

internal static class TagsDefinition
{
    public const string Name = "tags";

    public static SchemaDefinition Definition { get; } = new()
    {
        Name = Name,
        PrimaryKey = ["tag"],
        EndpointKey = "tag",
        DbExport = false,
        Fields =
        [
            CommonTypedefs.Tag with { Name = "tag" },
            new FieldDefinition { Name = "entity_name", Type = FieldType.String, Required = true, Description = "The name of the WoodRun entity being tagged." },
            CommonTypedefs.Uuid with { Name = "entity_id", Required = true },
        ],
    };
}

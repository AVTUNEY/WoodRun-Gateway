using WoodRun.Schema.Definitions;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Schema.Entities.Parameters;

internal static class ParametersDefinition
{
    public const string Name = "parameters";

    public static SchemaDefinition Definition { get; } = new()
    {
        Name = Name,
        PrimaryKey = ["key"],
        Workspaceable = false,
        GenerateAdminApi = false,
        CacheKey = ["key"],
        Fields =
        [
            CommonTypedefs.AutoTimestampSeconds with { Name = "created_at" },
            new FieldDefinition { Name = "key", Type = FieldType.String, Required = true, Unique = true, Description = "They key value of a parameter." },
            new FieldDefinition { Name = "value", Type = FieldType.String, Required = true, Description = "The value attached to the key." },
        ],
    };
}

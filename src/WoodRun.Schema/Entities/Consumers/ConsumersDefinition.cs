using WoodRun.Schema.Definitions;
using WoodRun.Schema.EntityChecks;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Schema.Entities.Consumers;

internal static class ConsumersDefinition
{
    public const string Name = "consumers";

    public static SchemaDefinition Definition { get; } = new()
    {
        Name = Name,
        PrimaryKey = ["id"],
        EndpointKey = "username",
        Workspaceable = true,
        Fields =
        [
            CommonTypedefs.Uuid with { Name = "id" },
            CommonTypedefs.AutoTimestampSeconds with { Name = "created_at" },
            CommonTypedefs.AutoTimestampSeconds with { Name = "updated_at" },
            new FieldDefinition
            {
                Name = "username",
                Type = FieldType.String,
                Unique = true,
                Description = "The unique username of the Consumer. You must send at least one of username or custom_id with the request.",
            },
            new FieldDefinition
            {
                Name = "custom_id",
                Type = FieldType.String,
                Unique = true,
                Description = "Stores the existing unique ID of the consumer. You must send at least one of username or custom_id with the request.",
            },
            CommonTypedefs.Tags with { Name = "tags" },
        ],
        EntityChecks = [new AtLeastOneOfCheck(["custom_id", "username"])],
    };
}

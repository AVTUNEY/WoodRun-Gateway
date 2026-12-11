using WoodRun.Schema.Definitions;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Schema.Entities.Snis;

internal static class SnisDefinition
{
    public const string Name = "snis";

    public static SchemaDefinition Definition { get; } = new()
    {
        Name = Name,
        PrimaryKey = ["id"],
        EndpointKey = "name",
        Workspaceable = true,
        Fields =
        [
            CommonTypedefs.Uuid with { Name = "id" },
            NetworkTypedefs.WildcardHost with { Name = "name", Required = true, Unique = true, UniqueAcrossWorkspaces = true },
            CommonTypedefs.AutoTimestampSeconds with { Name = "created_at" },
            CommonTypedefs.AutoTimestampSeconds with { Name = "updated_at" },
            CommonTypedefs.Tags with { Name = "tags" },
            new FieldDefinition
            {
                Name = "certificate",
                Type = FieldType.Foreign,
                Reference = "certificates",
                Required = true,
                Description = "The id (a UUID) of the certificate with which to associate the SNI hostname.",
            },
        ],
    };
}

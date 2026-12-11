using WoodRun.Schema.Definitions;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Auth.Session;

internal static class SessionMetadatasSchema
{
    public const string Name = "session_metadatas";

    public static SchemaDefinition Definition { get; } = new()
    {
        Name = Name,
        PrimaryKey = ["id"],
        GenerateAdminApi = false,
        DbExport = false,
        Fields =
        [
            CommonTypedefs.Uuid with { Name = "id" },
            new FieldDefinition { Name = "session", Type = FieldType.Foreign, Reference = SessionsSchema.Name, Required = true, OnDelete = "cascade" },
            new FieldDefinition { Name = "sid", Type = FieldType.String },
            new FieldDefinition { Name = "audience", Type = FieldType.String },
            new FieldDefinition { Name = "subject", Type = FieldType.String },
            CommonTypedefs.AutoTimestampSeconds with { Name = "created_at" },
        ],
    };
}

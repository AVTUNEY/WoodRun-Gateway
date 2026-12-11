using WoodRun.Schema.Definitions;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Auth.Session;

internal static class SessionsSchema
{
    public const string Name = "sessions";
    public const string SessionIdField = "session_id";
    public const string DataField = "data";

    public static SchemaDefinition Definition { get; } = new()
    {
        Name = Name,
        PrimaryKey = ["id"],
        EndpointKey = SessionIdField,
        CacheKey = [SessionIdField],
        Ttl = true,
        DbExport = false,
        Fields =
        [
            CommonTypedefs.Uuid with { Name = "id" },
            new FieldDefinition { Name = SessionIdField, Type = FieldType.String, Unique = true, Required = true },
            new FieldDefinition { Name = "expires", Type = FieldType.Integer },
            new FieldDefinition { Name = DataField, Type = FieldType.String },
            CommonTypedefs.AutoTimestampSeconds with { Name = "created_at" },
        ],
    };
}

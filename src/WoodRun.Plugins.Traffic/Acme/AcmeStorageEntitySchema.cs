using WoodRun.Schema.Definitions;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Traffic.Acme;

internal static class AcmeStorageEntitySchema
{
    public const string Name = "acme_storage";
    public const string KeyField = "key";
    public const string ValueField = "value";

    public static SchemaDefinition Definition { get; } = new()
    {
        Name = Name,
        PrimaryKey = ["id"],
        CacheKey = [KeyField],
        Ttl = true,
        Fields =
        [
            CommonTypedefs.Uuid with { Name = "id" },
            new FieldDefinition { Name = KeyField, Type = FieldType.String, Required = true, Unique = true, Auto = true },
            new FieldDefinition { Name = ValueField, Type = FieldType.String, Required = true, Auto = true },
            CommonTypedefs.AutoTimestampSeconds with { Name = "created_at" },
        ],
    };
}

using WoodRun.Schema.Definitions;
using WoodRun.Schema.EntityChecks;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Schema.Entities.Keys;

internal static class KeysDefinition
{
    public const string Name = "keys";

    public static IReadOnlyList<string> KeyFormats { get; } = ["jwk", "pem"];

    public static SchemaDefinition Definition { get; } = new()
    {
        Name = Name,
        PrimaryKey = ["id"],
        CacheKey = ["kid", "set"],
        EndpointKey = "name",
        Workspaceable = true,
        Fields =
        [
            CommonTypedefs.Uuid with { Name = "id" },
            new FieldDefinition
            {
                Name = "set",
                Type = FieldType.Foreign,
                Description = "The id of the Key Set with which to associate the key.",
                Required = false,
                Reference = "key_sets",
                OnDelete = "cascade",
            },
            new FieldDefinition { Name = "name", Type = FieldType.String, Description = "The name to associate with the given keys.", Required = false, Unique = true },
            new FieldDefinition { Name = "kid", Type = FieldType.String, Description = "A unique identifier for a key.", Required = true, Unique = false },
            new FieldDefinition
            {
                Name = "jwk",
                Type = FieldType.String,
                Description = "A JSON Web Key represented as a string.",
                Referenceable = true,
                Encrypted = true,
            },
            CryptoTypedefs.Pem with { Name = "pem" },
            CommonTypedefs.Tags with { Name = "tags" },
            CommonTypedefs.AutoTimestampSeconds with { Name = "created_at" },
            CommonTypedefs.AutoTimestampSeconds with { Name = "updated_at" },
        ],
        EntityChecks =
        [
            new MutuallyExclusiveCheck(KeyFormats),
            new AtLeastOneOfCheck(KeyFormats),
            new CustomEntityCheck(["jwk", "pem", "kid"], KeyMaterialCheck.Check),
        ],
    };
}

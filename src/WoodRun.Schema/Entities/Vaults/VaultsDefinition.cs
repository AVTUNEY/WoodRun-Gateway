using System.Text.RegularExpressions;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Schema.Entities.Vaults;

internal static partial class VaultsDefinition
{
    public const string Name = "vaults";

    public static IReadOnlyList<string> BundledVaults { get; } = ["env"];

    public static LuaPattern PrefixPattern { get; } = new("^[a-z][a-z%d-]-[a-z%d]+$", Prefix());

    public static SchemaDefinition Create(IReadOnlyList<string> loadedVaults) => new()
    {
        Name = Name,
        TableName = "sm_vaults",
        PrimaryKey = ["id"],
        CacheKey = ["prefix"],
        EndpointKey = "prefix",
        Workspaceable = true,
        SubschemaKey = "name",
        SubschemaError = "vault '%s' is not installed",
        AdminApiName = "vaults",
        Fields =
        [
            CommonTypedefs.Uuid with { Name = "id" },
            new FieldDefinition
            {
                Name = "prefix",
                Type = FieldType.String,
                Required = true,
                Unique = true,
                UniqueAcrossWorkspaces = true,
                Match = PrefixPattern,
                NotOneOf = CommonTypedefs.Literals(loadedVaults.Distinct(StringComparer.Ordinal)),
                Description = "The unique prefix (or identifier) for this Vault configuration.",
            },
            new FieldDefinition { Name = "name", Type = FieldType.String, Required = true, Description = "The name of the Vault that's going to be added." },
            new FieldDefinition { Name = "description", Type = FieldType.String, Description = "The description of the Vault entity." },
            new FieldDefinition
            {
                Name = "config",
                Type = FieldType.Record,
                Abstract = true,
                Description = "The configuration properties for the Vault which can be found on the vaults' documentation page.",
            },
            CommonTypedefs.AutoTimestampSeconds with { Name = "created_at" },
            CommonTypedefs.AutoTimestampSeconds with { Name = "updated_at" },
            CommonTypedefs.Tags with { Name = "tags" },
        ],
    };

    [GeneratedRegex(@"^[a-z][a-z0-9-]*?[a-z0-9]+\z", RegexOptions.CultureInvariant)]
    private static partial Regex Prefix();
}

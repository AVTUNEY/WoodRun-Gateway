using WoodRun.Core.Tools;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Schema.Entities.Targets;

internal static class TargetsDefinition
{
    public const string Name = "targets";

    private const double MaxWeight = 65535;
    private const string InvalidTarget = "Invalid target; not a valid hostname or ip address";
    private const string NamedPrefix = "Invalid target ('";
    private const string NamedSuffix = "'); not a valid hostname or ip address";

    public static SchemaDefinition Definition { get; } = new()
    {
        Name = Name,
        PrimaryKey = ["id"],
        CacheKey = ["upstream", "target"],
        EndpointKey = "target",
        Workspaceable = true,
        Fields =
        [
            CommonTypedefs.Uuid with { Name = "id" },
            CommonTypedefs.AutoTimestampMilliseconds with { Name = "created_at" },
            CommonTypedefs.AutoTimestampMilliseconds with { Name = "updated_at" },
            new FieldDefinition
            {
                Name = "upstream",
                Type = FieldType.Foreign,
                Reference = "upstreams",
                Required = true,
                OnDelete = "cascade",
                Description = "The unique identifier or the name of the upstream for which to update the target.",
            },
            new FieldDefinition
            {
                Name = "target",
                Type = FieldType.String,
                Required = true,
                CustomValidator = TextCheck.From(FindTargetError),
                Description = "The target address (ip or hostname) and port.",
            },
            new FieldDefinition
            {
                Name = "weight",
                Type = FieldType.Integer,
                Default = 100,
                Between = new NumberRange(0, MaxWeight),
                Description = "The weight this target gets within the upstream loadbalancer (0-65535).",
            },
            CommonTypedefs.Tags with { Name = "tags" },
        ],
    };

    private static string? FindTargetError(string target)
    {
        if (HostAddresses.Normalize(target).IsValid)
        {
            return null;
        }

        return Utf8Text.IsValid(target) ? NamedPrefix + target + NamedSuffix : InvalidTarget;
    }
}

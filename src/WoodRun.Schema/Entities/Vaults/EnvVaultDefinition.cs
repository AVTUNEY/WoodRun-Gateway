using System.Text.RegularExpressions;
using WoodRun.Schema.Definitions;

namespace WoodRun.Schema.Entities.Vaults;

internal static partial class EnvVaultDefinition
{
    public const string Name = "env";

    public static LuaPattern PrefixPattern { get; } = new("^[%a_-][%a%d_-]*$", EnvironmentPrefix());

    public static SchemaDefinition Definition { get; } = new()
    {
        Name = Name,
        Fields =
        [
            new FieldDefinition
            {
                Name = "config",
                Type = FieldType.Record,
                Fields =
                [
                    new FieldDefinition
                    {
                        Name = "prefix",
                        Type = FieldType.String,
                        Match = PrefixPattern,
                        Description = "The prefix for the environment variable that the value will be stored in.",
                    },
                ],
            },
        ],
    };

    [GeneratedRegex(@"^[A-Za-z_-][A-Za-z0-9_-]*\z", RegexOptions.CultureInvariant)]
    private static partial Regex EnvironmentPrefix();
}

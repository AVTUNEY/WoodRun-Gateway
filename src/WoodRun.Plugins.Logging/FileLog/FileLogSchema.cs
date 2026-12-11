using System.Text.RegularExpressions;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Logging.FileLog;

internal static partial class FileLogSchema
{
    public const string Name = "file-log";

    public static SchemaDefinition Definition { get; } = new()
    {
        Name = Name,
        Fields =
        [
            CommonTypedefs.Protocols with { Name = "protocols" },
            new FieldDefinition
            {
                Name = "config",
                Type = FieldType.Record,
                Fields =
                [
                    new FieldDefinition
                    {
                        Name = "path",
                        Type = FieldType.String,
                        Required = true,
                        Match = new LuaPattern("^[^%s*&%%\\`][^*&%%\\`]*[^%s*&%%\\`]$", FileName()),
                        Err = "not a valid filename",
                        Description = "The file path of the output log file. The plugin creates the log file if it doesn't exist yet.",
                    },
                    new FieldDefinition { Name = "reopen", Type = FieldType.Boolean, Required = true, Default = false, Description = "Determines whether the log file is closed and reopened on every request." },
                    PluginTypedefs.LuaCode with { Name = "custom_fields_by_lua" },
                ],
            },
        ],
    };

    [GeneratedRegex(@"^[^ \t\n\v\f\r*&%\\`][^*&%\\`]*[^ \t\n\v\f\r*&%\\`]\z", RegexOptions.CultureInvariant)]
    private static partial Regex FileName();
}

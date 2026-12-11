using WoodRun.Plugins.Logging.Syslog;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Logging.Loggly;

internal static class LogglySchema
{
    public const string Name = "loggly";
    public const string DefaultTag = "woodrun";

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
                    NetworkTypedefs.Host with { Name = "host", Default = "logs-01.loggly.com" },
                    CommonTypedefs.Port with { Name = "port", Default = 514 },
                    new FieldDefinition { Name = "key", Type = FieldType.String, Required = true, Encrypted = true, Referenceable = true },
                    new FieldDefinition
                    {
                        Name = "tags",
                        Type = FieldType.Set,
                        Default = Literal.Json($"""["{DefaultTag}"]"""),
                        Elements = new FieldDefinition { Type = FieldType.String },
                    },
                    Severity("log_level"),
                    Severity("successful_severity"),
                    Severity("client_errors_severity"),
                    Severity("server_errors_severity"),
                    new FieldDefinition { Name = "timeout", Type = FieldType.Number, Default = 10000 },
                    PluginTypedefs.LuaCode with { Name = "custom_fields_by_lua" },
                ],
            },
        ],
    };

    private static FieldDefinition Severity(string name) => new()
    {
        Name = name,
        Type = FieldType.String,
        Default = SyslogSeverity.Default,
        OneOf = [.. SyslogSeverity.Names.Select(static name => (Literal)name)],
    };
}

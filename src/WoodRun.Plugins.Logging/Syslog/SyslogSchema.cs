using WoodRun.Schema.Definitions;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Logging.Syslog;

internal static class SyslogSchema
{
    public const string Name = "syslog";

    public static readonly string[] Facilities =
    [
        "auth", "authpriv", "cron", "daemon", "ftp", "kern", "lpr", "mail", "news", "syslog", "user", "uucp",
        "local0", "local1", "local2", "local3", "local4", "local5", "local6", "local7",
    ];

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
                    Severity("log_level"),
                    Severity("successful_severity"),
                    Severity("client_errors_severity"),
                    Severity("server_errors_severity"),
                    PluginTypedefs.LuaCode with { Name = "custom_fields_by_lua" },
                    new FieldDefinition
                    {
                        Name = "facility",
                        Type = FieldType.String,
                        Default = "user",
                        Required = true,
                        OneOf = [.. Facilities.Select(static name => (Literal)name)],
                        Description = "The facility is used by the operating system to decide how to handle each log message.",
                    },
                ],
            },
        ],
    };

    private static FieldDefinition Severity(string name) => new()
    {
        Name = name,
        Type = FieldType.String,
        Default = SyslogSeverity.Default,
        Required = true,
        OneOf = [.. SyslogSeverity.Names.Select(static name => (Literal)name)],
    };
}

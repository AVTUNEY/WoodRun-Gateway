using WoodRun.Schema.Definitions;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Logging.UdpLog;

internal static class UdpLogSchema
{
    public const string Name = "udp-log";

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
                    NetworkTypedefs.Host with { Name = "host", Required = true },
                    CommonTypedefs.Port with { Name = "port", Required = true },
                    new FieldDefinition { Name = "timeout", Type = FieldType.Number, Default = 10000, Description = "An optional timeout in milliseconds when sending data to the upstream server." },
                    PluginTypedefs.LuaCode with { Name = "custom_fields_by_lua" },
                ],
            },
        ],
    };
}

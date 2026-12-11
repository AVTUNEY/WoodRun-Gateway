using WoodRun.Schema.Definitions;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Logging.TcpLog;

internal static class TcpLogSchema
{
    public const string Name = "tcp-log";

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
                    NetworkTypedefs.Host with { Name = "host", Required = true, Description = "The IP address or host name to send data to." },
                    CommonTypedefs.Port with { Name = "port", Required = true, Description = "The port to send data to on the upstream server." },
                    new FieldDefinition { Name = "timeout", Type = FieldType.Number, Default = 10000, Description = "An optional timeout in milliseconds when sending data to the upstream server." },
                    new FieldDefinition { Name = "keepalive", Type = FieldType.Number, Default = 60000, Description = "An optional value in milliseconds that defines how long an idle connection lives before being closed." },
                    new FieldDefinition { Name = "tls", Type = FieldType.Boolean, Required = true, Default = false, Description = "Indicates whether to perform a TLS handshake against the remote server." },
                    new FieldDefinition { Name = "tls_sni", Type = FieldType.String, Description = "An optional string that defines the SNI (Server Name Indication) hostname to send in the TLS handshake." },
                    PluginTypedefs.LuaCode with { Name = "custom_fields_by_lua", Description = "A list of key-value pairs, where the key is the name of a log field and the value is a chunk of Lua code, whose return value sets or replaces the log field value." },
                ],
            },
        ],
    };
}

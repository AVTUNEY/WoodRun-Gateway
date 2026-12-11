using WoodRun.Schema.Definitions;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Host.Tests.Plugins;

internal static class TestPluginSchemas
{
    public static SchemaDefinition Create(string name, params FieldDefinition[] configFields) => new()
    {
        Name = name,
        Fields =
        [
            CommonTypedefs.ProtocolsHttp with { Name = "protocols" },
            new FieldDefinition { Name = "config", Type = FieldType.Record, Required = true, Fields = configFields },
        ],
    };

    public static FieldDefinition Text(string name, string fallback) =>
        new() { Name = name, Type = FieldType.String, Default = fallback };
}

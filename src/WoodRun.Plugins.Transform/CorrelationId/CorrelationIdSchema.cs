using WoodRun.Schema.Definitions;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Transform.CorrelationId;

internal static class CorrelationIdSchema
{
    public const string Name = "correlation-id";
    public const string DefaultHeaderName = "WoodRun-Request-ID";

    public static SchemaDefinition Definition { get; } = new()
    {
        Name = Name,
        Fields =
        [
            CommonTypedefs.ProtocolsHttp with { Name = "protocols" },
            new FieldDefinition
            {
                Name = "config",
                Type = FieldType.Record,
                Fields =
                [
                    new FieldDefinition { Name = "header_name", Type = FieldType.String, Default = DefaultHeaderName, Description = "The HTTP header name to use for the correlation ID." },
                    new FieldDefinition
                    {
                        Name = "generator",
                        Type = FieldType.String,
                        Default = CorrelationIdGenerators.UuidCounter,
                        Required = true,
                        OneOf = [CorrelationIdGenerators.Uuid, CorrelationIdGenerators.UuidCounter, CorrelationIdGenerators.Tracker],
                        Description = "The generator to use for the correlation ID. Accepted values are `uuid`, `uuid#counter`, and `tracker`. See [Generators](#generators).",
                    },
                    new FieldDefinition { Name = "echo_downstream", Type = FieldType.Boolean, Required = true, Default = false, Description = "Whether to echo the header back to downstream (the client)." },
                ],
            },
        ],
    };
}

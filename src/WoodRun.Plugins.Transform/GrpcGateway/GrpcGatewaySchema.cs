using WoodRun.Schema.Definitions;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Transform.GrpcGateway;

internal static class GrpcGatewaySchema
{
    public const string Name = "grpc-gateway";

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
                    new FieldDefinition { Name = "proto", Type = FieldType.String, Required = false, Description = "Describes the gRPC types and methods." },
                ],
            },
        ],
    };
}

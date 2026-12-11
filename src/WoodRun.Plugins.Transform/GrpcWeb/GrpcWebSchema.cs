using WoodRun.Schema.Definitions;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Transform.GrpcWeb;

internal static class GrpcWebSchema
{
    public const string Name = "grpc-web";
    public const string DefaultAllowOrigin = "*";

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
                        Name = "proto",
                        Type = FieldType.String,
                        Required = false,
                        Description = "If present, describes the gRPC types and methods. Required to support payload transcoding. When absent, the web client must use application/grpw-web+proto content.",
                    },
                    new FieldDefinition
                    {
                        Name = "pass_stripped_path",
                        Type = FieldType.Boolean,
                        Required = false,
                        Description = "If set to `true` causes the plugin to pass the stripped request path to the upstream gRPC service.",
                    },
                    new FieldDefinition
                    {
                        Name = "allow_origin_header",
                        Type = FieldType.String,
                        Required = false,
                        Default = DefaultAllowOrigin,
                        Description = "The value of the `Access-Control-Allow-Origin` header in the response to the gRPC-Web client.",
                    },
                ],
            },
        ],
    };
}

using WoodRun.Schema.Definitions;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Traffic.RequestSizeLimiting;

internal static class RequestSizeLimitingSchema
{
    public const string Name = "request-size-limiting";
    public const string Megabytes = "megabytes";
    public const string Kilobytes = "kilobytes";
    public const string Bytes = "bytes";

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
                    new FieldDefinition { Name = "allowed_payload_size", Type = FieldType.Integer, Default = 128, Description = "Allowed request payload size in megabytes. Default is `128` megabytes (128000000 bytes)." },
                    new FieldDefinition { Name = "size_unit", Type = FieldType.String, Required = true, Default = Megabytes, OneOf = [Megabytes, Kilobytes, Bytes], Description = "Size unit can be set either in `bytes`, `kilobytes`, or `megabytes` (default)." },
                    new FieldDefinition { Name = "require_content_length", Type = FieldType.Boolean, Required = true, Default = false, Description = "Set to `true` to ensure a valid `Content-Length` header exists before reading the request body." },
                ],
            },
        ],
    };
}

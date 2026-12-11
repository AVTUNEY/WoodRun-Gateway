using System.Text.Json.Nodes;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Observability.Zipkin;

internal static class ZipkinSchema
{
    public const string Name = "zipkin";

    private static readonly Literal[] _headerTypes = ["preserve", "ignore", "b3", "b3-single", "w3c", "jaeger", "ot", "aws", "datadog", "gcp", "instana"];
    private static readonly Literal[] _defaultHeaderTypes = ["b3", "b3-single", "w3c", "jaeger", "ot", "aws", "datadog", "gcp", "instana"];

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
                    new FieldDefinition { Name = "local_service_name", Type = FieldType.String, Required = true, Default = "woodrun", Description = "The name of the service as displayed in Zipkin." },
                    NetworkTypedefs.Url with { Name = "http_endpoint" },
                    new FieldDefinition { Name = "sample_ratio", Type = FieldType.Number, Default = 0.001, Between = new NumberRange(0, 1), Description = "How often to sample requests that do not contain trace IDs. Set to `0` to turn sampling off, or to `1` to sample **all** requests. " },
                    new FieldDefinition { Name = "default_service_name", Type = FieldType.String, Description = "Set a default service name to override `unknown-service-name` in the Zipkin spans." },
                    new FieldDefinition { Name = "include_credential", Type = FieldType.Boolean, Required = true, Default = true, Description = "Specify whether the credential of the currently authenticated consumer should be included in metadata sent to the Zipkin server." },
                    new FieldDefinition { Name = "traceid_byte_count", Type = FieldType.Integer, Required = true, Default = 16, OneOf = [8, 16], Description = "The length in bytes of each request's Trace ID." },
                    HeaderType(),
                    DefaultHeaderType(),
                    new FieldDefinition { Name = "tags_header", Type = FieldType.String, Required = true, Default = "Zipkin-Tags", Description = "The Zipkin plugin will add extra headers to the tags associated with any HTTP requests that come with a header named as configured by this property." },
                    StaticTags(),
                    new FieldDefinition { Name = "http_span_name", Type = FieldType.String, Required = true, Default = "method", OneOf = ["method", "method_path"], Description = "Specify whether to include the HTTP path in the span name." },
                    CommonTypedefs.Timeout with { Name = "connect_timeout", Default = 2000 },
                    CommonTypedefs.Timeout with { Name = "send_timeout", Default = 5000 },
                    CommonTypedefs.Timeout with { Name = "read_timeout", Default = 5000 },
                    new FieldDefinition { Name = "http_response_header_for_traceid", Type = FieldType.String },
                    new FieldDefinition { Name = "phase_duration_flavor", Type = FieldType.String, Required = true, Default = "annotations", OneOf = ["annotations", "tags"], Description = "Specify whether to include the duration of each phase as an annotation or a tag." },
                    PluginTypedefs.Queue with { Name = "queue" },
                    TracingTypedefs.Propagation with { Name = "propagation", Default = Literal.Json("""{"default_format":"b3"}""") },
                ],
            },
        ],
    };

    private static FieldDefinition HeaderType() => new()
    {
        Name = "header_type",
        Type = FieldType.String,
        Required = true,
        Default = "preserve",
        OneOf = _headerTypes,
        Description = "All HTTP requests going through the plugin are tagged with a tracing HTTP request. This property codifies what kind of tracing header the plugin expects on incoming requests",
        Deprecation = new Deprecation { Message = "zipkin: config.header_type is deprecated, please use config.propagation options instead", RemovalInVersion = "4.0", OldDefault = "preserve" },
    };

    private static FieldDefinition DefaultHeaderType() => new()
    {
        Name = "default_header_type",
        Type = FieldType.String,
        Required = true,
        Default = "b3",
        OneOf = _defaultHeaderTypes,
        Description = "Allows specifying the type of header to be added to requests with no pre-existing tracing headers and when `config.header_type` is set to `\"preserve\"`. When `header_type` is set to any other value, `default_header_type` is ignored.",
        Deprecation = new Deprecation { Message = "zipkin: config.default_header_type is deprecated, please use config.propagation.default_format instead", RemovalInVersion = "4.0", OldDefault = "b3" },
    };

    private static FieldDefinition StaticTags() => new()
    {
        Name = "static_tags",
        Type = FieldType.Array,
        Description = "The tags specified on this property will be added to the generated request traces.",
        Elements = new FieldDefinition
        {
            Type = FieldType.Record,
            Fields =
            [
                new FieldDefinition { Name = "name", Type = FieldType.String, Required = true, NotOneOf = [.. ZipkinTags.Protected.Select(static tag => (Literal)tag)] },
                new FieldDefinition { Name = "value", Type = FieldType.String, Required = true },
            ],
        },
        CustomValidator = RejectRepeatedTags,
    };

    private static CheckResult RejectRepeatedTags(JsonNode tags)
    {
        if (tags is not JsonArray array)
        {
            return CheckResult.Ok;
        }

        var found = new HashSet<string>(StringComparer.Ordinal);
        foreach (var tag in array)
        {
            if (tag?["name"]?.GetValue<string>() is { } name && !found.Add(name))
            {
                return CheckResult.Fail(string.Concat("repeated tags are not allowed: ", name));
            }
        }

        return CheckResult.Ok;
    }
}

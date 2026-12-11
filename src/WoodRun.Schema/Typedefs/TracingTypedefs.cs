using WoodRun.Schema.Definitions;

namespace WoodRun.Schema.Typedefs;

public static class TracingTypedefs
{
    private static readonly Literal[] _extractors = ["jaeger", "ot", "datadog", "aws", "gcp", "instana", "w3c", "b3"];

    private static readonly Literal[] _injectors = ["b3-single", "jaeger", "ot", "datadog", "aws", "gcp", "instana", "w3c", "b3"];

    public static FieldDefinition Propagation { get; } = new()
    {
        Type = FieldType.Record,
        Fields =
        [
            new FieldDefinition
            {
                Name = "extract",
                Type = FieldType.Array,
                Elements = new FieldDefinition { Type = FieldType.String, OneOf = _extractors },
                Description = "Header formats used to extract tracing context from incoming requests. If multiple values are specified, the first one found will be used for extraction. If left empty, WoodRun will not extract any tracing context information from incoming requests and generate a trace with no parent and a new trace ID.",
            },
            new FieldDefinition
            {
                Name = "clear",
                Type = FieldType.Array,
                Elements = NetworkTypedefs.HeaderName with { Description = null },
                Description = "Header names to clear after context extraction. This allows to extract the context from a certain header and then remove it from the request, useful when extraction and injection are performed on different header formats and the original header should not be sent to the upstream. If left empty, no headers are cleared.",
            },
            new FieldDefinition
            {
                Name = "inject",
                Type = FieldType.Array,
                Elements = new FieldDefinition { Type = FieldType.String, OneOf = ["preserve", .. _injectors] },
                Description = "Header formats used to inject tracing context. The value `preserve` will use the same header format as the incoming request. If multiple values are specified, all of them will be used during injection. If left empty, WoodRun will not inject any tracing context information in outgoing requests.",
            },
            new FieldDefinition
            {
                Name = "default_format",
                Type = FieldType.String,
                OneOf = _injectors,
                Required = true,
                Description = "The default header format to use when extractors did not match any format in the incoming headers and `inject` is configured with the value: `preserve`. This can happen when no tracing header was found in the request, or the incoming tracing header formats were not included in `extract`.",
            },
        ],
    };
}

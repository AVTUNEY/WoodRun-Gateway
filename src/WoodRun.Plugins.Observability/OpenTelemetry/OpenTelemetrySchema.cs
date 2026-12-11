using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.EntityChecks;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Observability.OpenTelemetry;

internal static class OpenTelemetrySchema
{
    public const string Name = "opentelemetry";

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
                    NetworkTypedefs.Url with { Name = "traces_endpoint", Referenceable = true },
                    NetworkTypedefs.Url with { Name = "logs_endpoint", Referenceable = true },
                    Headers(),
                    ResourceAttributes(),
                    PluginTypedefs.Queue with { Name = "queue", Default = Literal.Json("""{"max_batch_size":200}""") },
                    Deprecated("batch_span_count", "The number of spans to be sent in a single batch.", "config.batch_span_count is deprecated, please use config.queue.max_batch_size instead", 200),
                    Deprecated("batch_flush_delay", "The delay, in seconds, between two consecutive batches.", "config.batch_flush_delay is deprecated, please use config.queue.max_coalescing_delay instead", 3),
                    CommonTypedefs.Timeout with { Name = "connect_timeout", Default = 1000 },
                    CommonTypedefs.Timeout with { Name = "send_timeout", Default = 5000 },
                    CommonTypedefs.Timeout with { Name = "read_timeout", Default = 5000 },
                    new FieldDefinition { Name = "http_response_header_for_traceid", Type = FieldType.String, Description = "Specifies a custom header for the `trace_id`. If set, the plugin sets the corresponding header in the response." },
                    HeaderType(),
                    new FieldDefinition { Name = "sampling_rate", Type = FieldType.Number, Between = new NumberRange(0, 1), Required = false, Description = "Tracing sampling rate for configuring the probability-based sampler. When set, this value supersedes the global `tracing_sampling_rate` setting from woodrun.conf." },
                    TracingTypedefs.Propagation with { Name = "propagation", Default = Literal.Json("""{"default_format":"w3c"}""") },
                ],
                EntityChecks = [new AtLeastOneOfCheck(["traces_endpoint", "logs_endpoint"])],
                ShorthandFields = [Endpoint()],
            },
        ],
    };

    private static FieldDefinition Headers() => new()
    {
        Name = "headers",
        Type = FieldType.Map,
        Keys = NetworkTypedefs.HeaderName,
        Values = new FieldDefinition { Type = FieldType.String, Referenceable = true },
        Description = "The custom headers to be added in the HTTP request sent to the OTLP server. This setting is useful for adding the authentication headers (token) for the APM backend.",
    };

    private static FieldDefinition ResourceAttributes() => new()
    {
        Name = "resource_attributes",
        Type = FieldType.Map,
        Description = "Attributes to add to the OpenTelemetry resource object, following the spec for Semantic Attributes. \nThe following attributes are automatically added:\n- `service.name`: The name of the service (default: `woodrun`).\n- `service.version`: The version of WoodRun.\n- `service.instance.id`: The node ID of WoodRun.\n\nYou can use this property to override default attribute values. For example, to override the default for `service.name`, you can specify `{ \"service.name\": \"my-service\" }`.",
        Keys = new FieldDefinition { Type = FieldType.String, Required = true },
        Values = new FieldDefinition { Type = FieldType.String, Required = true },
        CustomValidator = CheckAttributes,
    };

    private static FieldDefinition HeaderType() => new()
    {
        Name = "header_type",
        Type = FieldType.String,
        Required = false,
        Default = "preserve",
        OneOf = ["preserve", "ignore", "b3", "b3-single", "w3c", "jaeger", "ot", "aws", "gcp", "datadog", "instana"],
        Description = "All HTTP requests going through the plugin are tagged with a tracing HTTP request. This property codifies what kind of tracing header the plugin expects on incoming requests.",
        Deprecation = new Deprecation { Message = Message("config.header_type is deprecated, please use config.propagation options instead"), RemovalInVersion = "4.0", OldDefault = "preserve" },
    };

    private static FieldDefinition Deprecated(string name, string description, string message, double oldDefault) => new()
    {
        Name = name,
        Type = FieldType.Integer,
        Description = description,
        Deprecation = new Deprecation { Message = Message(message), RemovalInVersion = "4.0", OldDefault = oldDefault },
    };

    private static ShorthandField Endpoint() => new()
    {
        Field = NetworkTypedefs.Url with
        {
            Name = "endpoint",
            Referenceable = true,
            Deprecation = new Deprecation { Message = "OpenTelemetry: config.endpoint is deprecated, please use config.traces_endpoint instead", RemovalInVersion = "4.0" },
        },
        Expand = static value => new JsonObject { ["traces_endpoint"] = value?.DeepClone() },
    };

    private static string Message(string text) => string.Concat(Name, ": ", text);

    private static CheckResult CheckAttributes(JsonNode attributes)
    {
        foreach (var (_, value) in attributes.AsObject())
        {
            if (value is JsonValue text && text.GetValueKind() == JsonValueKind.String && text.GetValue<string>().Length == 0)
            {
                return CheckResult.Fail("required field missing");
            }
        }

        return CheckResult.Ok;
    }
}

using System.Text.RegularExpressions;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.EntityChecks;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Observability.Datadog;

internal static partial class DatadogSchema
{
    public const string Name = "datadog";
    public const string DefaultHost = "localhost";
    public const int DefaultPort = 8125;
    public const string DefaultPrefix = "woodrun";

    private const string TagPattern = "^.*[^:]$";

    private const string DefaultMetrics = """
        [
          {"name":"request_count","stat_type":"counter","sample_rate":1,"tags":["app:woodrun"],"consumer_identifier":"custom_id"},
          {"name":"latency","stat_type":"timer","tags":["app:woodrun"],"consumer_identifier":"custom_id"},
          {"name":"request_size","stat_type":"timer","tags":["app:woodrun"],"consumer_identifier":"custom_id"},
          {"name":"response_size","stat_type":"timer","tags":["app:woodrun"],"consumer_identifier":"custom_id"},
          {"name":"upstream_latency","stat_type":"timer","tags":["app:woodrun"],"consumer_identifier":"custom_id"},
          {"name":"gateway_latency","stat_type":"timer","tags":["app:woodrun"],"consumer_identifier":"custom_id"}
        ]
        """;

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
                    NetworkTypedefs.Host with { Name = "host", Referenceable = true, Default = DefaultHost },
                    CommonTypedefs.Port with { Name = "port", Default = DefaultPort },
                    Text("prefix", DefaultPrefix, "String to be attached as a prefix to a metric's name."),
                    Text("service_name_tag", DatadogTags.ServiceName, "String to be attached as the name of the service."),
                    Text("status_tag", DatadogTags.Status, "String to be attached as the tag of the HTTP status."),
                    Text("consumer_tag", DatadogTags.Consumer, "String to be attached as tag of the consumer."),
                    Deprecated("retry_count", FieldType.Integer, "Number of times to retry when sending data to the upstream server.", "datadog: config.retry_count no longer works, please use config.queue.max_retry_time instead", 10),
                    Deprecated("queue_size", FieldType.Integer, "Maximum number of log entries to be sent on each message to the upstream server.", "datadog: config.queue_size is deprecated, please use config.queue.max_batch_size instead", 1),
                    Deprecated("flush_timeout", FieldType.Number, "Optional time in seconds. If `queue_size` > 1, this is the max idle time before sending a log with less than `queue_size` records.", "datadog: config.flush_timeout is deprecated, please use config.queue.max_coalescing_delay instead", 2),
                    PluginTypedefs.Queue with { Name = "queue" },
                    Metrics(),
                ],
            },
        ],
    };

    private static FieldDefinition Metrics() => new()
    {
        Name = "metrics",
        Type = FieldType.Array,
        Required = true,
        Default = Literal.Json(DefaultMetrics),
        Description = "List of metrics to be logged.",
        Elements = new FieldDefinition
        {
            Type = FieldType.Record,
            Fields =
            [
                new FieldDefinition { Name = "name", Type = FieldType.String, Required = true, OneOf = SchemaLiterals.From(LogStatistics.Names), Description = "Datadog metric’s name" },
                new FieldDefinition { Name = "stat_type", Type = FieldType.String, Required = true, OneOf = SchemaLiterals.From(StatTypes.Datadog), Description = "Determines what sort of event the metric represents" },
                new FieldDefinition
                {
                    Name = "tags",
                    Type = FieldType.Array,
                    Description = "List of tags",
                    Elements = new FieldDefinition { Type = FieldType.String, Match = new LuaPattern(TagPattern, Tag()) },
                },
                new FieldDefinition { Name = "sample_rate", Type = FieldType.Number, Between = new NumberRange(0, 1), Description = "Sampling rate" },
                new FieldDefinition { Name = "consumer_identifier", Type = FieldType.String, OneOf = SchemaLiterals.From(ConsumerIdentifiers.Names), Description = "Authenticated user detail" },
            ],
            EntityChecks = [SampleRateRequired()],
        },
    };

    private static ConditionalCheck SampleRateRequired() => new()
    {
        IfField = "stat_type",
        IfMatch = new FieldDefinition { OneOf = [StatTypes.Counter, StatTypes.Gauge] },
        ThenField = "sample_rate",
        ThenMatch = new FieldDefinition { Required = true },
    };

    private static FieldDefinition Text(string name, string fallback, string description) =>
        new() { Name = name, Type = FieldType.String, Default = fallback, Description = description };

    private static FieldDefinition Deprecated(string name, FieldType type, string description, string message, double oldDefault) => new()
    {
        Name = name,
        Type = type,
        Description = description,
        Deprecation = new Deprecation { Message = message, RemovalInVersion = "4.0", OldDefault = oldDefault },
    };

    [GeneratedRegex(@"^.*[^:]\z", RegexOptions.CultureInvariant | RegexOptions.Singleline)]
    private static partial Regex Tag();
}

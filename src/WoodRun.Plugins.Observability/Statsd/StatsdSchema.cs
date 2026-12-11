using System.Text.RegularExpressions;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.EntityChecks;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Observability.Statsd;

internal static partial class StatsdSchema
{
    public const string Name = "statsd";
    public const string DefaultHost = "localhost";
    public const int DefaultPort = 8125;
    public const string DefaultPrefix = "woodrun";
    public const double MaxUdpPacketSize = 65507;

    private const string StatusCodeRange = "^[0-9]+-[0-9]+$";

    private const string DefaultMetrics = """
        [
          {"name":"request_count","stat_type":"counter","sample_rate":1},
          {"name":"latency","stat_type":"timer"},
          {"name":"request_size","stat_type":"counter","sample_rate":1},
          {"name":"status_count","stat_type":"counter","sample_rate":1},
          {"name":"response_size","stat_type":"counter","sample_rate":1},
          {"name":"unique_users","stat_type":"set"},
          {"name":"request_per_user","stat_type":"counter","sample_rate":1},
          {"name":"upstream_latency","stat_type":"timer"},
          {"name":"gateway_latency","stat_type":"timer"},
          {"name":"status_count_per_user","stat_type":"counter","sample_rate":1},
          {"name":"status_count_per_workspace","stat_type":"counter","sample_rate":1},
          {"name":"status_count_per_user_per_route","stat_type":"counter","sample_rate":1},
          {"name":"shdict_usage","stat_type":"gauge","sample_rate":1}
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
                    NetworkTypedefs.Host with { Name = "host", Default = DefaultHost, Description = "The IP address or hostname of StatsD server to send data to." },
                    CommonTypedefs.Port with { Name = "port", Default = DefaultPort, Description = "The port of StatsD server to send data to." },
                    new FieldDefinition { Name = "prefix", Type = FieldType.String, Default = DefaultPrefix, Description = "String to prefix to each metric's name." },
                    Metrics(),
                    AllowStatusCodes(),
                    new FieldDefinition { Name = "udp_packet_size", Type = FieldType.Number, Between = new NumberRange(0, MaxUdpPacketSize), Default = 0 },
                    new FieldDefinition { Name = "use_tcp", Type = FieldType.Boolean, Default = false },
                    new FieldDefinition { Name = "hostname_in_prefix", Type = FieldType.Boolean, Default = false },
                    IdentifierDefault("consumer_identifier_default", ConsumerIdentifiers.CustomId, ConsumerIdentifiers.Names),
                    IdentifierDefault("service_identifier_default", StatsdIdentifiers.ServiceNameOrHost, StatsdIdentifiers.Services),
                    IdentifierDefault("workspace_identifier_default", StatsdIdentifiers.WorkspaceId, StatsdIdentifiers.Workspaces),
                    Deprecated("retry_count", FieldType.Integer, "statsd: config.retry_count no longer works, please use config.queue.max_retry_time instead", 10),
                    Deprecated("queue_size", FieldType.Integer, "statsd: config.queue_size is deprecated, please use config.queue.max_batch_size instead", 1),
                    Deprecated("flush_timeout", FieldType.Number, "statsd: config.flush_timeout is deprecated, please use config.queue.max_coalescing_delay instead", 2),
                    new FieldDefinition { Name = "tag_style", Type = FieldType.String, Required = false, OneOf = SchemaLiterals.From(StatsdTagStyles.All) },
                    PluginTypedefs.Queue with { Name = "queue" },
                ],
            },
        ],
    };

    private static FieldDefinition Metrics() => new()
    {
        Name = "metrics",
        Type = FieldType.Array,
        Default = Literal.Json(DefaultMetrics),
        Description = "List of metrics to be logged.",
        Elements = new FieldDefinition
        {
            Type = FieldType.Record,
            Fields =
            [
                new FieldDefinition { Name = "name", Type = FieldType.String, Required = true, OneOf = SchemaLiterals.From(StatsdMetricNames.All), Description = "StatsD metric’s name." },
                new FieldDefinition { Name = "stat_type", Type = FieldType.String, Required = true, OneOf = SchemaLiterals.From(StatTypes.Statsd), Description = "Determines what sort of event a metric represents." },
                new FieldDefinition { Name = "sample_rate", Type = FieldType.Number, Gt = 0, Description = "Sampling rate" },
                new FieldDefinition { Name = "consumer_identifier", Type = FieldType.String, OneOf = SchemaLiterals.From(ConsumerIdentifiers.Names), Description = "Authenticated user detail." },
                new FieldDefinition { Name = "service_identifier", Type = FieldType.String, OneOf = SchemaLiterals.From(StatsdIdentifiers.Services), Description = "Service detail." },
                new FieldDefinition { Name = "workspace_identifier", Type = FieldType.String, OneOf = SchemaLiterals.From(StatsdIdentifiers.Workspaces), Description = "Workspace detail." },
            ],
            EntityChecks = [SampleRateRequired()],
        },
    };

    private static FieldDefinition AllowStatusCodes() => new()
    {
        Name = "allow_status_codes",
        Type = FieldType.Array,
        Description = "List of status code ranges that are allowed to be logged in metrics.",
        Elements = new FieldDefinition { Type = FieldType.String, Match = new LuaPattern(StatusCodeRange, StatusCodeRangePattern()) },
    };

    private static ConditionalCheck SampleRateRequired() => new()
    {
        IfField = "stat_type",
        IfMatch = new FieldDefinition { OneOf = [StatTypes.Counter, StatTypes.Gauge] },
        ThenField = "sample_rate",
        ThenMatch = new FieldDefinition { Required = true },
    };

    private static FieldDefinition IdentifierDefault(string name, string fallback, IReadOnlyList<string> identifiers) =>
        new() { Name = name, Type = FieldType.String, Required = true, Default = fallback, OneOf = SchemaLiterals.From(identifiers) };

    private static FieldDefinition Deprecated(string name, FieldType type, string message, double oldDefault) => new()
    {
        Name = name,
        Type = type,
        Deprecation = new Deprecation { Message = message, RemovalInVersion = "4.0", OldDefault = oldDefault },
    };

    [GeneratedRegex(@"^[0-9]+-[0-9]+\z", RegexOptions.CultureInvariant)]
    private static partial Regex StatusCodeRangePattern();
}

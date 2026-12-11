using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Logging.HttpLog;

internal static partial class HttpLogSchema
{
    public const string Name = "http-log";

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
                    NetworkTypedefs.Url with { Name = "http_endpoint", Required = true, Encrypted = true, Referenceable = true },
                    new FieldDefinition { Name = "method", Type = FieldType.String, Default = "POST", OneOf = ["POST", "PUT", "PATCH"], Description = "An optional method used to send data to the HTTP server. Supported values are `POST` (default), `PUT`, and `PATCH`." },
                    new FieldDefinition { Name = "content_type", Type = FieldType.String, Default = "application/json", OneOf = ["application/json", "application/json; charset=utf-8"], Description = "Indicates the type of data sent. The only available option is `application/json`." },
                    new FieldDefinition { Name = "timeout", Type = FieldType.Number, Default = 10000, Description = "An optional timeout in milliseconds when sending data to the upstream server." },
                    new FieldDefinition { Name = "keepalive", Type = FieldType.Number, Default = 60000, Description = "An optional value in milliseconds that defines how long an idle connection will live before being closed." },
                    Deprecated("retry_count", FieldType.Integer, "Number of times to retry when sending data to the upstream server.", "http-log: config.retry_count no longer works, please use config.queue.max_retry_time instead", 10),
                    Deprecated("queue_size", FieldType.Integer, "Maximum number of log entries to be sent on each message to the upstream server.", "http-log: config.queue_size is deprecated, please use config.queue.max_batch_size instead", 1),
                    Deprecated("flush_timeout", FieldType.Number, "Optional time in seconds. If `queue_size` > 1, this is the max idle time before sending a log with less than `queue_size` records.", "http-log: config.flush_timeout is deprecated, please use config.queue.max_coalescing_delay instead", 2),
                    Headers(),
                    PluginTypedefs.Queue with { Name = "queue" },
                    PluginTypedefs.LuaCode with { Name = "custom_fields_by_lua" },
                ],
                CustomValidator = Check,
            },
        ],
    };

    private static FieldDefinition Deprecated(string name, FieldType type, string description, string message, double oldDefault) => new()
    {
        Name = name,
        Type = type,
        Description = description,
        Deprecation = new Deprecation { Message = message, RemovalInVersion = "4.0", OldDefault = oldDefault },
    };

    private static FieldDefinition Headers() => new()
    {
        Name = "headers",
        Type = FieldType.Map,
        Keys = NetworkTypedefs.HeaderName with
        {
            MatchNone =
            [
                new PatternRule(new LuaPattern("^[Hh][Oo][Ss][Tt]$", HostHeader()), "cannot contain 'Host' header"),
                new PatternRule(new LuaPattern("^[Cc][Oo][Nn][Tt][Ee][Nn][Tt]%-[Ll][Ee][nn][Gg][Tt][Hh]$", ContentLengthHeader()), "cannot contain 'Content-Length' header"),
                new PatternRule(new LuaPattern("^[Cc][Oo][Nn][Tt][Ee][Nn][Tt]%-[Tt][Yy][Pp][Ee]$", ContentTypeHeader()), "cannot contain 'Content-Type' header"),
            ],
        },
        Values = new FieldDefinition { Type = FieldType.String, Referenceable = true },
        Description = "An optional table of headers included in the HTTP message to the upstream server. Values are indexed by header name, and each header name accepts a single string.",
    };

    private static CheckResult Check(JsonNode config)
    {
        var endpoint = config["http_endpoint"]?.GetValue<string>();
        var hasUserInfo = endpoint is not null && Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) && uri.UserInfo.Length > 0;
        var hasAuthorization = config["headers"] is JsonObject headers && headers.Any(static header => header.Key.Equals("authorization", StringComparison.OrdinalIgnoreCase));
        return hasUserInfo && hasAuthorization
            ? CheckResult.Fail("specifying both an 'Authorization' header and user info in 'http_endpoint' is not allowed")
            : CheckResult.Ok;
    }

    [GeneratedRegex("^[Hh][Oo][Ss][Tt]$", RegexOptions.CultureInvariant)]
    private static partial Regex HostHeader();

    [GeneratedRegex("^[Cc][Oo][Nn][Tt][Ee][Nn][Tt]-[Ll][Ee][n][Gg][Tt][Hh]$", RegexOptions.CultureInvariant)]
    private static partial Regex ContentLengthHeader();

    [GeneratedRegex("^[Cc][Oo][Nn][Tt][Ee][Nn][Tt]-[Tt][Yy][Pp][Ee]$", RegexOptions.CultureInvariant)]
    private static partial Regex ContentTypeHeader();
}

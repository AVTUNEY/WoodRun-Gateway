using System.Globalization;
using System.Text.Json.Nodes;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.EntityChecks;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Traffic.RateLimiting;

internal static class RateLimitingSchema
{
    public const string Name = "rate-limiting";

    private static readonly string[] _periods = ["second", "minute", "hour", "day", "month", "year"];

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
                    .. _periods.Select(static period => new FieldDefinition { Name = period, Type = FieldType.Number, Gt = 0, Description = $"The number of HTTP requests that can be made per {period}." }),
                    new FieldDefinition { Name = "limit_by", Type = FieldType.String, Default = "consumer", OneOf = ["consumer", "credential", "ip", "service", "header", "path"], Description = "The entity that is used when aggregating the limits." },
                    NetworkTypedefs.HeaderName with { Name = "header_name" },
                    NetworkTypedefs.Path with { Name = "path" },
                    new FieldDefinition { Name = "policy", Type = FieldType.String, Default = "local", LenMin = 0, OneOf = ["local", "cluster", "redis"], Description = "The rate-limiting policies to use for retrieving and incrementing the limits." },
                    new FieldDefinition { Name = "fault_tolerant", Type = FieldType.Boolean, Required = true, Default = true, Description = "A boolean value that determines if the requests should be proxied even if WoodRun has troubles connecting a third-party data store. If `true`, requests will be proxied anyway, effectively disabling the rate-limiting function until the data store is working again. If `false`, then the clients will see `500` errors." },
                    PluginTypedefs.Redis with { Name = "redis" },
                    new FieldDefinition { Name = "hide_client_headers", Type = FieldType.Boolean, Required = true, Default = false, Description = "Optionally hide informative response headers." },
                    new FieldDefinition { Name = "error_code", Type = FieldType.Number, Default = 429, Gt = 0, Description = "Set a custom error code to return when the rate limit is exceeded." },
                    new FieldDefinition { Name = "error_message", Type = FieldType.String, Default = "API rate limit exceeded", Description = "Set a custom error message to return when the rate limit is exceeded." },
                    new FieldDefinition { Name = "sync_rate", Type = FieldType.Number, Required = true, Default = -1, Description = "How often to sync counter data to the central data store. A value of -1 results in synchronous behavior." },
                ],
                CustomValidator = Check,
                ShorthandFields = RateLimitingShorthands.All,
            },
        ],
        EntityChecks =
        [
            new AtLeastOneOfCheck([.. _periods.Select(static period => "config." + period)]),
            Required("config.policy", "redis", "config.redis.host"),
            Required("config.policy", "redis", "config.redis.port"),
            Required("config.policy", "redis", "config.redis.timeout"),
            Required("config.limit_by", "header", "config.header_name"),
            Required("config.limit_by", "path", "config.path"),
        ],
    };

    private static ConditionalCheck Required(string ifField, string value, string thenField) => new()
    {
        IfField = ifField,
        IfMatch = new FieldDefinition { Eq = value },
        ThenField = thenField,
        ThenMatch = new FieldDefinition { Required = true },
    };

    private static CheckResult Check(JsonNode config)
    {
        for (var lower = 0; lower < _periods.Length; lower++)
        {
            if (Number(config, _periods[lower]) is not { } lowerLimit)
            {
                continue;
            }

            for (var upper = lower + 1; upper < _periods.Length; upper++)
            {
                if (Number(config, _periods[upper]) is { } upperLimit && upperLimit < lowerLimit)
                {
                    return CheckResult.Fail(string.Create(CultureInfo.InvariantCulture, $"The limit for {_periods[upper]}({upperLimit:0.0}) cannot be lower than the limit for {_periods[lower]}({lowerLimit:0.0})"));
                }
            }
        }

        var policy = config["policy"]?.GetValue<string>();
        var syncRate = Number(config, "sync_rate");
        if (policy != "redis" && syncRate != -1)
        {
            return CheckResult.Fail("sync_rate can only be used with the redis policy");
        }

        return policy == "redis" && syncRate != -1 && syncRate < 0.02
            ? CheckResult.Fail("sync_rate must be greater than 0.02, or -1 to disable")
            : CheckResult.Ok;
    }

    private static double? Number(JsonNode config, string name) =>
        config[name] is JsonValue value && value.TryGetValue<double>(out var number) ? number : null;
}

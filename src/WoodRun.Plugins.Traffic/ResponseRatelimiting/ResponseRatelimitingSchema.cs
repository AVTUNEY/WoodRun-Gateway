using System.Globalization;
using System.Text.Json.Nodes;
using WoodRun.Plugins.Traffic.RateLimiting;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.EntityChecks;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Traffic.ResponseRatelimiting;

internal static class ResponseRatelimitingSchema
{
    public const string Name = "response-ratelimiting";
    public const string DefaultHeaderName = "x-woodrun-limit";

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
                    new FieldDefinition { Name = "header_name", Type = FieldType.String, Default = DefaultHeaderName, Description = "The name of the response header used to increment the counters." },
                    new FieldDefinition { Name = "limit_by", Type = FieldType.String, Default = "consumer", OneOf = ["consumer", "credential", "ip"], Description = "The entity that will be used when aggregating the limits: `consumer`, `credential`, `ip`. If the `consumer` or the `credential` cannot be determined, the system will always fallback to `ip`." },
                    new FieldDefinition { Name = "policy", Type = FieldType.String, Default = "local", OneOf = ["local", "cluster", "redis"], Description = "The rate-limiting policies to use for retrieving and incrementing the limits." },
                    new FieldDefinition { Name = "fault_tolerant", Type = FieldType.Boolean, Required = true, Default = true, Description = "A boolean value that determines if the requests should be proxied even if WoodRun has troubles connecting a third-party datastore. If `true`, requests will be proxied anyway, effectively disabling the rate-limiting function until the datastore is working again. If `false`, then the clients will see `500` errors." },
                    PluginTypedefs.Redis with { Name = "redis" },
                    new FieldDefinition { Name = "block_on_first_violation", Type = FieldType.Boolean, Required = true, Default = false, Description = "A boolean value that determines if the requests should be blocked as soon as one limit is being exceeded. This will block requests that are supposed to consume other limits too." },
                    new FieldDefinition { Name = "hide_client_headers", Type = FieldType.Boolean, Required = true, Default = false, Description = "Optionally hide informative response headers." },
                    Limits(),
                ],
                ShorthandFields = RateLimitingShorthands.For(Name),
            },
        ],
        EntityChecks =
        [
            Required("config.redis.host"),
            Required("config.redis.port"),
            Required("config.redis.timeout"),
        ],
    };

    private static FieldDefinition Limits() => new()
    {
        Name = "limits",
        Type = FieldType.Map,
        Required = true,
        LenMin = 1,
        Keys = new FieldDefinition { Type = FieldType.String },
        Values = new FieldDefinition
        {
            Type = FieldType.Record,
            Required = true,
            Fields = [.. _periods.Select(static period => new FieldDefinition { Name = period, Type = FieldType.Number, Gt = 0 })],
            CustomValidator = CheckPeriodsOrder,
            EntityChecks = [new AtLeastOneOfCheck(_periods)],
        },
        Description = "A map that defines rate limits for the plugin.",
    };

    private static ConditionalCheck Required(string thenField) => new()
    {
        IfField = "config.policy",
        IfMatch = new FieldDefinition { Eq = ResponseRatelimitingPolicy.Redis },
        ThenField = thenField,
        ThenMatch = new FieldDefinition { Required = true },
    };

    private static CheckResult CheckPeriodsOrder(JsonNode limit)
    {
        for (var lower = 0; lower < _periods.Length; lower++)
        {
            if (Number(limit, _periods[lower]) is not { } lowerLimit)
            {
                continue;
            }

            for (var upper = lower + 1; upper < _periods.Length; upper++)
            {
                if (Number(limit, _periods[upper]) is { } upperLimit && upperLimit < lowerLimit)
                {
                    return CheckResult.Fail(string.Create(CultureInfo.InvariantCulture, $"the limit for {_periods[upper]}({upperLimit:0.0}) cannot be lower than the limit for {_periods[lower]}({lowerLimit:0.0})"));
                }
            }
        }

        return CheckResult.Ok;
    }

    private static double? Number(JsonNode limit, string name) =>
        limit[name] is JsonValue value && value.TryGetValue<double>(out var number) ? number : null;
}

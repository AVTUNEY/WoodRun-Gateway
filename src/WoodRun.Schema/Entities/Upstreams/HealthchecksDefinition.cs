using WoodRun.Schema.Definitions;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Schema.Entities.Upstreams;

internal static class HealthchecksDefinition
{
    private const double MaxSeconds = 65535;
    private const double MaxConcurrency = 2147483648;
    private const double MaxCounter = 255;
    private const double MinStatus = 100;
    private const double MaxStatus = 999;
    private const double MaxThreshold = 100;

    private static readonly FieldDefinition _checkType = new()
    {
        Type = FieldType.String,
        OneOf = CommonTypedefs.Literals(["tcp", "http", "https", "grpc", "grpcs"]),
        Default = "http",
    };

    private static readonly FieldDefinition _seconds = new() { Type = FieldType.Number, Between = new NumberRange(0, MaxSeconds) };

    private static readonly FieldDefinition _positiveInteger = new() { Type = FieldType.Integer, Between = new NumberRange(1, MaxConcurrency) };

    private static readonly FieldDefinition _counter = new() { Type = FieldType.Integer, Between = new NumberRange(0, MaxCounter) };

    private static readonly FieldDefinition _httpStatuses = new()
    {
        Type = FieldType.Array,
        Elements = new FieldDefinition { Type = FieldType.Integer, Between = new NumberRange(MinStatus, MaxStatus) },
    };

    public static FieldDefinition Field { get; } = new()
    {
        Name = "healthchecks",
        Type = FieldType.Record,
        Default = Literal.Json(HealthcheckDefaults.Json),
        Fields =
        [
            Record("active", HealthcheckDefaults.ActiveJson, ActiveFields()),
            Record("passive", HealthcheckDefaults.PassiveJson, PassiveFields()),
            new FieldDefinition { Name = "threshold", Type = FieldType.Number, Default = 0, Between = new NumberRange(0, MaxThreshold) },
        ],
        Description = "The array of healthchecks.",
    };

    private static IReadOnlyList<FieldDefinition> ActiveFields() =>
    [
        _checkType with { Name = "type", Default = "http" },
        _seconds with { Name = "timeout", Default = 1 },
        _positiveInteger with { Name = "concurrency", Default = 10 },
        NetworkTypedefs.Path with { Name = "http_path", Default = "/" },
        NetworkTypedefs.Sni with { Name = "https_sni", Required = false },
        new FieldDefinition { Name = "https_verify_certificate", Type = FieldType.Boolean, Default = true, Required = true },
        RouterTypedefs.Headers with { Name = "headers", Required = false },
        Record("healthy", HealthcheckDefaults.ActiveHealthyJson,
        [
            _seconds with { Name = "interval", Default = 0 },
            _httpStatuses with { Name = "http_statuses", Default = Literal.Json("[200, 302]") },
            _counter with { Name = "successes", Default = 0 },
        ]),
        Record("unhealthy", HealthcheckDefaults.ActiveUnhealthyJson,
        [
            _seconds with { Name = "interval", Default = 0 },
            _httpStatuses with { Name = "http_statuses", Default = Literal.Json("[429, 404, 500, 501, 502, 503, 504, 505]") },
            _counter with { Name = "tcp_failures", Default = 0 },
            _counter with { Name = "timeouts", Default = 0 },
            _counter with { Name = "http_failures", Default = 0 },
        ]),
    ];

    private static IReadOnlyList<FieldDefinition> PassiveFields() =>
    [
        _checkType with { Name = "type", Default = "http" },
        Record("healthy", HealthcheckDefaults.PassiveHealthyJson,
        [
            _httpStatuses with { Name = "http_statuses", Default = Literal.Json(HealthcheckDefaults.PassiveHealthyStatusesJson) },
            _counter with { Name = "successes", Default = 0 },
        ]),
        Record("unhealthy", HealthcheckDefaults.PassiveUnhealthyJson,
        [
            _httpStatuses with { Name = "http_statuses", Default = Literal.Json("[429, 500, 503]") },
            _counter with { Name = "tcp_failures", Default = 0 },
            _counter with { Name = "timeouts", Default = 0 },
            _counter with { Name = "http_failures", Default = 0 },
        ]),
    ];

    private static FieldDefinition Record(string name, string defaultJson, IReadOnlyList<FieldDefinition> fields) => new()
    {
        Name = name,
        Type = FieldType.Record,
        Fields = fields,
        Default = Literal.Json(defaultJson),
    };
}

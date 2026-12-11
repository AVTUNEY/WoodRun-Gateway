using WoodRun.Schema.Definitions;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Observability.Prometheus;

internal static class PrometheusSchema
{
    public const string Name = "prometheus";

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
                    Flag("per_consumer", "A boolean value that determines if per-consumer metrics should be collected. If enabled, the `woodrun_http_requests_total` and `woodrun_bandwidth_bytes` metrics fill in the consumer label when available."),
                    Flag("status_code_metrics", "A boolean value that determines if status code metrics should be collected. If enabled, `http_requests_total`, `stream_sessions_total` metrics will be exported."),
                    Flag("ai_metrics", "A boolean value that determines if ai metrics should be collected. If enabled, the `ai_llm_requests_total`, `ai_llm_cost_total` and `ai_llm_tokens_total` metrics will be exported."),
                    Flag("latency_metrics", "A boolean value that determines if latency metrics should be collected. If enabled, `gateway_latency_ms`, `upstream_latency_ms` and `request_latency_ms` metrics will be exported."),
                    Flag("bandwidth_metrics", "A boolean value that determines if bandwidth metrics should be collected. If enabled, `bandwidth_bytes` and `stream_sessions_total` metrics will be exported."),
                    Flag("upstream_health_metrics", "A boolean value that determines if upstream metrics should be collected. If enabled, `upstream_target_health` metric will be exported."),
                    Flag("wasm_metrics", "A boolean value that determines if Wasm metrics should be collected."),
                ],
            },
        ],
    };

    private static FieldDefinition Flag(string name, string description) =>
        new() { Name = name, Type = FieldType.Boolean, Default = false, Description = description };
}

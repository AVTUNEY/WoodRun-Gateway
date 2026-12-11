using System.Text.Json.Serialization;
using WoodRun.Plugins.Observability.Datadog;
using WoodRun.Plugins.Observability.OpenTelemetry;
using WoodRun.Plugins.Observability.Prometheus;
using WoodRun.Plugins.Observability.Statsd;
using WoodRun.Plugins.Observability.Zipkin;

namespace WoodRun.Plugins.Observability;

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower)]
[JsonSerializable(typeof(PrometheusConfig))]
[JsonSerializable(typeof(OpenTelemetryConfig))]
[JsonSerializable(typeof(StatsdConfig))]
[JsonSerializable(typeof(DatadogConfig))]
[JsonSerializable(typeof(ZipkinConfig))]
internal sealed partial class ObservabilityJsonContext : JsonSerializerContext;

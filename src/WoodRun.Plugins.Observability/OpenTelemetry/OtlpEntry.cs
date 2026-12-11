using WoodRun.Pdk.Tracing.Instrumentation;

namespace WoodRun.Plugins.Observability.OpenTelemetry;

internal readonly record struct OtlpEntry(byte[] Resource, byte[] TraceId, GatewaySpan Span);

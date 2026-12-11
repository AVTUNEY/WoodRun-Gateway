namespace WoodRun.Pdk.Tracing;

internal readonly record struct TraceInjection(string? FormatKey, string? TraceId, string? Error);

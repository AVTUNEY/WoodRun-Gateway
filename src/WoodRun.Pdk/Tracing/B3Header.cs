namespace WoodRun.Pdk.Tracing;

internal sealed record B3Header(string? TraceId, string? SpanId, string? ParentId, bool? ShouldSample, string? Flags, bool InvalidId);

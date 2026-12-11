namespace WoodRun.Pdk.Tracing.Instrumentation;

public readonly record struct SpanTag(string Key, string? Text, long Number);

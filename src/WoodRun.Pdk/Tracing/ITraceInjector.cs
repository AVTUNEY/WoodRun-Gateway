namespace WoodRun.Pdk.Tracing;

internal interface ITraceInjector
{
    bool RequiresIds { get; }

    IReadOnlyList<int> TraceIdSizes { get; }

    void AddHeaders(TraceContext context, List<KeyValuePair<string, string>> headers);

    string? FormatTraceId(byte[]? traceId);
}

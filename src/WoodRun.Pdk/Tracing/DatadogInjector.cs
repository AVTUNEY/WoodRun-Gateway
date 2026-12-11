namespace WoodRun.Pdk.Tracing;

internal sealed class DatadogInjector : ITraceInjector
{
    public bool RequiresIds => false;

    public IReadOnlyList<int> TraceIdSizes { get; } = [8];

    public void AddHeaders(TraceContext context, List<KeyValuePair<string, string>> headers)
    {
        if (context.TraceId is not null)
        {
            headers.Add(new("x-datadog-trace-id", TraceIds.ToDecimal(context.TraceId)));
        }

        if (context.SpanId is not null)
        {
            headers.Add(new("x-datadog-parent-id", TraceIds.ToDecimal(context.SpanId)));
        }

        if (context.ShouldSample is { } sampled)
        {
            headers.Add(new("x-datadog-sampling-priority", sampled ? "1" : "0"));
        }
    }

    public string? FormatTraceId(byte[]? traceId) => traceId is null ? null : TraceIds.ToDecimal(traceId);
}

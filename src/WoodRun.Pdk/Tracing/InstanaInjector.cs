namespace WoodRun.Pdk.Tracing;

internal sealed class InstanaInjector : ITraceInjector
{
    public bool RequiresIds => false;

    public IReadOnlyList<int> TraceIdSizes { get; } = [16, 8];

    public void AddHeaders(TraceContext context, List<KeyValuePair<string, string>> headers)
    {
        if (context.TraceId is not null)
        {
            headers.Add(new("x-instana-t", TraceIds.ToHex(context.TraceId)));
        }

        if (context.SpanId is not null)
        {
            headers.Add(new("x-instana-s", TraceIds.ToHex(context.SpanId)));
        }

        if (context.ShouldSample is { } sampled)
        {
            headers.Add(new("x-instana-l", sampled ? "1" : "0"));
        }
    }

    public string? FormatTraceId(byte[]? traceId) => traceId is null ? null : TraceIds.ToHex(traceId);
}

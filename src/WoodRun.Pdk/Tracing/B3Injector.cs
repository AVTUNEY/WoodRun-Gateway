namespace WoodRun.Pdk.Tracing;

internal sealed class B3Injector : ITraceInjector
{
    public bool RequiresIds => false;

    public IReadOnlyList<int> TraceIdSizes { get; } = [16, 8];

    public void AddHeaders(TraceContext context, List<KeyValuePair<string, string>> headers)
    {
        if (context.TraceId is not null && context.SpanId is not null)
        {
            headers.Add(new("x-b3-traceid", TraceIds.ToHex(context.TraceId)));
            headers.Add(new("x-b3-spanid", TraceIds.ToHex(context.SpanId)));
            if (context.ParentId is not null)
            {
                headers.Add(new("x-b3-parentspanid", TraceIds.ToHex(context.ParentId)));
            }
        }

        headers.Add(context.Flags is not null
            ? new("x-b3-flags", context.Flags)
            : new("x-b3-sampled", context.ShouldSample == true ? "1" : "0"));
    }

    public string? FormatTraceId(byte[]? traceId) => traceId is null ? "" : TraceIds.ToHex(traceId);
}

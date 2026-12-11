namespace WoodRun.Pdk.Tracing;

internal sealed class B3Extractor : ITraceExtractor
{
    public IReadOnlyList<string> Headers { get; } =
        ["b3", "tracestate", "x-b3-traceid", "x-b3-spanid", "x-b3-parentspanid", "x-b3-sampled", "x-b3-flags"];

    public TraceContext? Read(TraceHeaders headers)
    {
        var single = B3SingleHeader.Read(headers);
        var multi = B3MultiHeader.Read(headers);
        var traceId = Valid(single)?.TraceId ?? Valid(multi)?.TraceId;
        var spanId = Valid(single)?.SpanId ?? Valid(multi)?.SpanId;
        var parentId = Valid(single)?.ParentId ?? Valid(multi)?.ParentId;
        if (traceId is null)
        {
            spanId = null;
            parentId = null;
        }

        return new TraceContext
        {
            TraceId = traceId is null ? null : TraceIds.FromHex(traceId),
            SpanId = spanId is null ? null : TraceIds.FromHex(spanId),
            ParentId = parentId is null ? null : TraceIds.FromHex(parentId),
            ReuseSpanId = true,
            ShouldSample = single?.ShouldSample ?? multi.ShouldSample,
            Flags = single?.Flags ?? multi.Flags,
            SingleHeader = single is not null,
        };
    }

    private static B3Header? Valid(B3Header? header) => header is { InvalidId: false } ? header : null;
}

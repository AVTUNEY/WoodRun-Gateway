namespace WoodRun.Pdk.Tracing;

internal sealed class JaegerExtractor : ITraceExtractor
{
    private const string TraceHeader = "uber-trace-id";
    private const string BaggagePrefix = "uberctx-";

    public IReadOnlyList<string> Headers { get; } = [TraceHeader];

    public TraceContext? Read(TraceHeaders headers)
    {
        var header = headers.Value(TraceHeader);
        if (string.IsNullOrEmpty(header))
        {
            return null;
        }

        var parts = header.Split(':');
        if (parts.Length != 4 || !TraceIds.AreHex(parts))
        {
            return Ignore(headers, "invalid jaeger uber-trace-id header; ignoring.");
        }

        var (traceId, spanId, parentId, flags) = (parts[0], parts[1], parts[2], parts[3]);
        if (traceId.Length > 32 || TraceIds.IsZero(traceId))
        {
            return Ignore(headers, "invalid jaeger trace ID; ignoring.");
        }

        if (parentId.Length != 16 && !TraceIds.IsZero(parentId))
        {
            headers.Warn("invalid jaeger parent ID; ignoring.");
        }

        if (spanId.Length > 16 || TraceIds.IsZero(spanId))
        {
            return Ignore(headers, "invalid jaeger span ID; ignoring.");
        }

        return flags.Length is not 1 and not 2 ? Ignore(headers, "invalid jaeger flags; ignoring.") : new TraceContext
        {
            TraceId = TraceIds.FromHex(traceId),
            SpanId = TraceIds.FromHex(spanId),
            ParentId = TraceIds.FromHex(parentId),
            ReuseSpanId = true,
            ShouldSample = Convert.ToInt32(flags, 16) % 2 == 1,
            Baggage = headers.Baggage(BaggagePrefix),
        };
    }

    private static TraceContext? Ignore(TraceHeaders headers, string message)
    {
        headers.Warn(message);
        return null;
    }
}

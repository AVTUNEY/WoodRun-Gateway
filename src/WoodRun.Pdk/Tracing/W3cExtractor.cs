namespace WoodRun.Pdk.Tracing;

internal sealed class W3cExtractor : ITraceExtractor
{
    private const string Traceparent = "traceparent";
    private const string SupportedVersion = "00";

    public IReadOnlyList<string> Headers { get; } = [Traceparent];

    public TraceContext? Read(TraceHeaders headers)
    {
        var traceparent = headers.Value(Traceparent);
        if (string.IsNullOrEmpty(traceparent))
        {
            return null;
        }

        var parts = traceparent.Split('-');
        if (parts.Length != 4 || !TraceIds.AreHex(parts))
        {
            return Ignore(headers, "invalid W3C traceparent header; ignoring.");
        }

        var (version, traceId, parentId, flags) = (parts[0], parts[1], parts[2], parts[3]);
        var error = version != SupportedVersion ? "invalid W3C Trace Context version; ignoring."
            : traceId.Length != 32 || TraceIds.IsZero(traceId) ? "invalid W3C trace context trace ID; ignoring."
            : parentId.Length != 16 || TraceIds.IsZero(parentId) ? "invalid W3C trace context parent ID; ignoring."
            : flags.Length != 2 ? "invalid W3C trace context flags; ignoring."
            : null;
        if (error is not null)
        {
            return Ignore(headers, error);
        }

        var flagsNumber = Convert.ToInt32(flags, 16);
        return new TraceContext
        {
            TraceId = TraceIds.FromHex(traceId),
            SpanId = TraceIds.FromHex(parentId),
            ShouldSample = flagsNumber % 2 == 1,
            W3cFlags = flagsNumber,
        };
    }

    private static TraceContext? Ignore(TraceHeaders headers, string message)
    {
        headers.Warn(message);
        return null;
    }
}

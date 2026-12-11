namespace WoodRun.Pdk.Tracing;

internal sealed class OtExtractor : ITraceExtractor
{
    private const string SampledHeader = "ot-tracer-sampled";
    private const string TraceIdHeader = "ot-tracer-traceid";
    private const string SpanIdHeader = "ot-tracer-spanid";
    private const string BaggagePrefix = "ot-baggage-";

    public IReadOnlyList<string> Headers { get; } = [SampledHeader, TraceIdHeader, SpanIdHeader];

    public TraceContext? Read(TraceHeaders headers)
    {
        var shouldSample = SampledFlag.Read(headers, SampledHeader);
        var traceId = headers.Value(TraceIdHeader);
        var spanId = headers.Value(SpanIdHeader);
        var invalid = Invalid(headers, TraceIdHeader, traceId, true) | Invalid(headers, SpanIdHeader, spanId, false);
        var hasIds = traceId is not null && !invalid;
        return new TraceContext
        {
            TraceId = hasIds ? TraceIds.FromHex(traceId!) : null,
            SpanId = hasIds && spanId is not null ? TraceIds.FromHex(spanId) : null,
            ShouldSample = shouldSample,
            Baggage = headers.Baggage(BaggagePrefix),
        };
    }

    private static bool Invalid(TraceHeaders headers, string name, string? value, bool allowLong)
    {
        if (!headers.Has(name))
        {
            return false;
        }

        var validLength = value is not null && (value.Length == 16 || (allowLong && value.Length == 32));
        if (validLength && TraceIds.IsHex(value))
        {
            return false;
        }

        headers.Warn(string.Concat(name, " header invalid; ignoring."));
        return true;
    }
}

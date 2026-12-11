namespace WoodRun.Pdk.Tracing;

internal sealed class OtInjector : ITraceInjector
{
    private const string BaggagePrefix = "ot-baggage-";

    public bool RequiresIds => true;

    public IReadOnlyList<int> TraceIdSizes { get; } = [8, 16];

    public void AddHeaders(TraceContext context, List<KeyValuePair<string, string>> headers)
    {
        headers.Add(new("ot-tracer-traceid", TraceIds.ToHex(context.TraceId!)));
        headers.Add(new("ot-tracer-spanid", TraceIds.ToHex(context.SpanId!)));
        if (context.ShouldSample is { } sampled)
        {
            headers.Add(new("ot-tracer-sampled", sampled ? "1" : "0"));
        }

        TraceBaggage.Add(context, BaggagePrefix, headers);
    }

    public string? FormatTraceId(byte[]? traceId) => traceId is null ? null : TraceIds.ToHex(traceId);
}

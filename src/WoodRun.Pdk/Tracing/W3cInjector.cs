using System.Globalization;

namespace WoodRun.Pdk.Tracing;

internal sealed class W3cInjector : ITraceInjector
{
    public bool RequiresIds => true;

    public IReadOnlyList<int> TraceIdSizes { get; } = [16];

    public void AddHeaders(TraceContext context, List<KeyValuePair<string, string>> headers)
    {
        var sampled = context.ShouldSample == true ? "01" : "00";
        var traceparent = string.Create(CultureInfo.InvariantCulture, stackalloc char[64], $"00-{TraceIds.ToHex(context.TraceId!)}-{TraceIds.ToHex(context.SpanId!)}-{sampled}");
        headers.Add(new("traceparent", traceparent));
    }

    public string? FormatTraceId(byte[]? traceId) => traceId is null ? null : TraceIds.ToHex(traceId);
}

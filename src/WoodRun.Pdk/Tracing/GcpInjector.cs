using System.Globalization;

namespace WoodRun.Pdk.Tracing;

internal sealed class GcpInjector : ITraceInjector
{
    public bool RequiresIds => true;

    public IReadOnlyList<int> TraceIdSizes { get; } = [16];

    public void AddHeaders(TraceContext context, List<KeyValuePair<string, string>> headers)
    {
        var sampled = context.ShouldSample == true ? "1" : "0";
        var value = string.Create(CultureInfo.InvariantCulture, stackalloc char[96], $"{TraceIds.ToHex(context.TraceId!)}/{TraceIds.ToDecimal(context.SpanId!)};o={sampled}");
        headers.Add(new("x-cloud-trace-context", value));
    }

    public string? FormatTraceId(byte[]? traceId) => traceId is null ? null : TraceIds.ToHex(traceId);
}

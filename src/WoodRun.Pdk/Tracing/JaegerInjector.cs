using System.Globalization;

namespace WoodRun.Pdk.Tracing;

internal sealed class JaegerInjector : ITraceInjector
{
    private const string BaggagePrefix = "uberctx-";

    public bool RequiresIds => true;

    public IReadOnlyList<int> TraceIdSizes { get; } = [16, 8];

    public void AddHeaders(TraceContext context, List<KeyValuePair<string, string>> headers)
    {
        var parent = context.ParentId is null ? "0" : TraceIds.ToHex(context.ParentId);
        var sampled = context.ShouldSample == true ? "01" : "00";
        var value = string.Create(CultureInfo.InvariantCulture, stackalloc char[96], $"{TraceIds.ToHex(context.TraceId!)}:{TraceIds.ToHex(context.SpanId!)}:{parent}:{sampled}");
        headers.Add(new("uber-trace-id", value));
        TraceBaggage.Add(context, BaggagePrefix, headers);
    }

    public string? FormatTraceId(byte[]? traceId) => traceId is null ? null : TraceIds.ToHex(traceId);
}

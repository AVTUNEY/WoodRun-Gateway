using System.Globalization;

namespace WoodRun.Pdk.Tracing;

internal sealed class AwsInjector : ITraceInjector
{
    private const int TimestampLength = 8;

    public bool RequiresIds => true;

    public IReadOnlyList<int> TraceIdSizes { get; } = [16];

    public void AddHeaders(TraceContext context, List<KeyValuePair<string, string>> headers)
    {
        var traceId = TraceIds.ToHex(context.TraceId!);
        var sampled = context.ShouldSample == true ? "1" : "0";
        var value = string.Create(CultureInfo.InvariantCulture, stackalloc char[96], $"Root=1-{traceId.AsSpan(0, TimestampLength)}-{traceId.AsSpan(TimestampLength)};Parent={TraceIds.ToHex(context.SpanId!)};Sampled={sampled}");
        headers.Add(new("x-amzn-trace-id", value));
    }

    public string? FormatTraceId(byte[]? traceId) => traceId is null ? null : TraceIds.ToHex(traceId);
}

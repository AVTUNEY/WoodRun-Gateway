using System.Globalization;

namespace WoodRun.Pdk.Tracing;

internal sealed class B3SingleInjector : ITraceInjector
{
    public bool RequiresIds => false;

    public IReadOnlyList<int> TraceIdSizes { get; } = [16, 8];

    public void AddHeaders(TraceContext context, List<KeyValuePair<string, string>> headers)
    {
        var sampled = context.Flags == "1" ? "d" : context.ShouldSample switch
        {
            true => "1",
            false => "0",
            null => null,
        };
        if (context.TraceId is null || context.SpanId is null)
        {
            headers.Add(new("b3", sampled ?? "0"));
            return;
        }

        var sampledPart = sampled is null ? "" : string.Concat("-", sampled);
        var parentPart = context.ParentId is null ? "" : string.Concat("-", TraceIds.ToHex(context.ParentId));
        headers.Add(new("b3", string.Create(CultureInfo.InvariantCulture, stackalloc char[96], $"{TraceIds.ToHex(context.TraceId)}-{TraceIds.ToHex(context.SpanId)}{sampledPart}{parentPart}")));
    }

    public string? FormatTraceId(byte[]? traceId) => traceId is null ? "" : TraceIds.ToHex(traceId);
}

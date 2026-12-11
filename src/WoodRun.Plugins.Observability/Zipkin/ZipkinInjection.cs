using WoodRun.Pdk.Tracing;

namespace WoodRun.Plugins.Observability.Zipkin;

internal static class ZipkinInjection
{
    public static TraceExtraction From(TraceExtraction extraction, ZipkinSpan proxy)
    {
        var context = extraction.Context.Copy();
        context.TraceId = proxy.TraceId;
        context.SpanId = proxy.SpanId;
        context.ParentId = proxy.ParentId ?? context.ParentId;
        context.ShouldSample = proxy.ShouldSample ? true : null;
        context.Baggage = proxy.Baggage ?? context.Baggage;
        return new TraceExtraction(context, extraction.Format);
    }
}

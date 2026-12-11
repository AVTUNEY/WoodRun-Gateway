using WoodRun.Pdk.Tracing;
using static WoodRun.Pdk.Tests.Tracing.ModuleIds;

namespace WoodRun.Pdk.Tests.Tracing;

internal static class ModuleCases
{
    private const string FixedTraceId = "0af7651916cd43dd8448eb211c80319d";
    private const string FixedSpanId = "8448eb211c80319e";

    public static IEnumerable<ModuleCase> All()
    {
        yield return new("extract empty, inject empty (propagation disabled)", Headers1, Settings([], []), Identity, Headers1);
        yield return new("extract = ignore, inject single header", Headers1, Settings([], ["w3c"]), Fixed,
            Merge(Headers1, ("traceparent", $"00-{FixedTraceId}-{FixedSpanId}-01")));
        yield return new("extract = ignore, inject multiple headers", Headers1, Settings([], ["w3c", "b3-single"]), Fixed,
            Merge(Headers1, ("traceparent", $"00-{FixedTraceId}-{FixedSpanId}-01"), ("b3", $"{FixedTraceId}-{FixedSpanId}-1")));
        yield return new("extract = ignore, inject = preserve, no default setting", Headers1, Settings([], ["preserve"]), Fixed,
            Merge(Headers1, ("traceparent", $"00-{FixedTraceId}-{FixedSpanId}-01")));
        yield return new("extract = ignore, inject = preserve, uses default format", Headers1, Settings([], ["preserve"], defaultFormat: "datadog"), Fixed,
            Merge(Headers1, ("x-datadog-trace-id", "9532127138774266269"), ("x-datadog-parent-id", "9532127138774266270"), ("x-datadog-sampling-priority", "1")));
        yield return new("extract configured with header not found in request, inject = preserve, uses default format", Headers1,
            Settings(["datadog"], ["preserve"], defaultFormat: "ot"), static context => context.IsEmpty ? Fixed(context) : context,
            Merge(Headers1, ("ot-tracer-sampled", "1"), ("ot-tracer-spanid", FixedSpanId), ("ot-tracer-traceid", "8448eb211c80319d")));
        yield return new("extract configured with header found in request, inject = preserve + other formats", Headers1,
            Settings(["b3", "w3c", "jaeger"], ["w3c", "preserve", "b3-single"]), TransformAll,
            Merge(Headers1,
                ("traceparent", $"00-{Transform(TraceId16B3)}-{Transform(SpanId8B3)}-01"),
                ("x-b3-traceid", Transform(TraceId16B3)),
                ("x-b3-spanid", Transform(SpanId8B3)),
                ("x-b3-sampled", "1"),
                ("x-b3-parentspanid", Transform(SpanId8B3Parent)),
                ("b3", $"{Transform(TraceId16B3)}-{Transform(SpanId8B3)}-1-{Transform(SpanId8B3Parent)}")));
        yield return new("extract configured with header formats, injection disabled", Headers1,
            Settings(["gcp", "aws", "ot", "datadog", "b3", "w3c", "jaeger"], []), Fixed, Headers1);
        yield return new("extract configured with header formats, b3 first", Headers1, Settings(["b3", "w3c", "jaeger"], ["w3c"]), TransformIds,
            Merge(Headers1, ("traceparent", $"00-{Transform(TraceId16B3)}-{Transform(SpanId8B3)}-01")));
        yield return new("extract configured with header formats, w3c first", Headers1, Settings(["w3c", "b3", "jaeger"], ["w3c"]), TransformIds,
            Merge(Headers1, ("traceparent", $"00-{Transform(TraceId16W3c)}-{Transform(SpanId8W3c)}-01")));
        yield return new("extract configured with header formats, missing first header", Headers1, Settings(["datadog", "jaeger", "b3"], ["w3c"]), TransformIds,
            Merge(Headers1, ("traceparent", $"00-{Transform(TraceId16Jaeger)}-{Transform(SpanId8Jaeger)}-01")));
        yield return new("extract configured with header formats, multiple injection", Headers1, Settings(["w3c", "b3", "jaeger"], ["datadog", "w3c"]), TransformIds,
            Merge(Headers1,
                ("traceparent", $"00-{Transform(TraceId16W3c)}-{Transform(SpanId8W3c)}-01"),
                ("x-datadog-trace-id", Transform(TraceId8W3cDecimal)),
                ("x-datadog-parent-id", Transform(SpanId8W3cDecimal)),
                ("x-datadog-sampling-priority", "1")));
        yield return new("extract = b3, 64b id, inject = b3 and w3c", Headers2, Settings(["b3"], ["w3c", "b3"]), TransformAll,
            Merge(Headers2,
                ("traceparent", $"00-{Transform(Padding + TraceId8B3)}-{Transform(SpanId8B3)}-01"),
                ("x-b3-traceid", Transform(TraceId8B3)),
                ("x-b3-spanid", Transform(SpanId8B3)),
                ("x-b3-sampled", "1"),
                ("x-b3-parentspanid", Transform(SpanId8B3Parent))));
        yield return new("extract = b3, 128b id, inject = b3 and w3c", Headers1, Settings(["b3"], ["w3c", "b3"]), TransformAll,
            Merge(Headers1,
                ("traceparent", $"00-{Transform(TraceId16B3)}-{Transform(SpanId8B3)}-01"),
                ("x-b3-traceid", Transform(TraceId16B3)),
                ("x-b3-spanid", Transform(SpanId8B3)),
                ("x-b3-sampled", "1"),
                ("x-b3-parentspanid", Transform(SpanId8B3Parent))));
        yield return new("extract configured with header formats, inject = preserve (matches jaeger)", Headers1,
            Settings(["datadog", "jaeger", "b3"], ["preserve"]), TransformAll,
            Merge(Headers1, ("uber-trace-id", $"{Transform(TraceId16Jaeger)}:{Transform(SpanId8Jaeger)}:{Transform(SpanId8JaegerParent)}:01")));
        yield return new("clear = b3 and w3c", Headers1,
            Settings(["datadog", "jaeger", "b3", "w3c"], ["preserve"], ["x-b3-traceid", "x-b3-spanid", "x-b3-sampled", "x-b3-parentspanid", "traceparent"]),
            TransformAll,
            new Dictionary<string, string> { ["uber-trace-id"] = $"{Transform(TraceId16Jaeger)}:{Transform(SpanId8Jaeger)}:{Transform(SpanId8JaegerParent)}:01" });
    }

    private static PropagationSettings Settings(string[] extract, string[] inject, string[]? clear = null, string defaultFormat = TraceFormats.W3c) =>
        new PropagationSettings { Extract = extract, Inject = inject, Clear = clear, DefaultFormat = defaultFormat }.WithHeaderType(null);
}

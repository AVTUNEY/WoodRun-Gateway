using System.Collections.Frozen;

namespace WoodRun.Pdk.Tracing;

internal static class TraceInjectors
{
    private static readonly FrozenDictionary<string, ITraceInjector> _injectors = new Dictionary<string, ITraceInjector>
    {
        [TraceFormats.W3c] = new W3cInjector(),
        [TraceFormats.B3] = new B3Injector(),
        [TraceFormats.B3Single] = new B3SingleInjector(),
        [TraceFormats.Jaeger] = new JaegerInjector(),
        [TraceFormats.Ot] = new OtInjector(),
        [TraceFormats.Datadog] = new DatadogInjector(),
        [TraceFormats.Aws] = new AwsInjector(),
        [TraceFormats.Gcp] = new GcpInjector(),
        [TraceFormats.Instana] = new InstanaInjector(),
    }.ToFrozenDictionary(StringComparer.Ordinal);

    public static TraceInjection Inject(string format, TraceContext source, List<KeyValuePair<string, string>> headers)
    {
        var injector = _injectors[format];
        if (injector.RequiresIds && (source.TraceId is null || source.SpanId is null))
        {
            var missing = source.TraceId is null ? "trace_id" : "span_id";
            return new TraceInjection(null, null, string.Concat(format, " injector context is invalid: field ", missing, " not found in context"));
        }

        var context = Resize(source.Copy(), injector);
        injector.AddHeaders(context, headers);
        var key = format == TraceFormats.B3Single ? TraceFormats.B3 : format;
        return new TraceInjection(key, injector.FormatTraceId(context.TraceId), null);
    }

    private static TraceContext Resize(TraceContext context, ITraceInjector injector)
    {
        var sizes = injector.TraceIdSizes;
        var size = context.TraceIdOriginalSize is { } original && Contains(sizes, original) ? original : sizes[0];
        context.TraceId = TraceIds.ToSize(context.TraceId, size);
        context.SpanId = TraceIds.ToSize(context.SpanId, TraceIds.SpanIdSize);
        context.ParentId = TraceIds.ToSize(context.ParentId, TraceIds.SpanIdSize);
        return context;
    }

    private static bool Contains(IReadOnlyList<int> sizes, int size)
    {
        foreach (var candidate in sizes)
        {
            if (candidate == size)
            {
                return true;
            }
        }

        return false;
    }
}

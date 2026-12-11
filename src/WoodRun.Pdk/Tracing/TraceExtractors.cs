using System.Collections.Frozen;

namespace WoodRun.Pdk.Tracing;

internal static class TraceExtractors
{
    private static readonly FrozenDictionary<string, ITraceExtractor> _extractors = new Dictionary<string, ITraceExtractor>
    {
        [TraceFormats.W3c] = new W3cExtractor(),
        [TraceFormats.B3] = new B3Extractor(),
        [TraceFormats.Jaeger] = new JaegerExtractor(),
        [TraceFormats.Ot] = new OtExtractor(),
        [TraceFormats.Datadog] = new DatadogExtractor(),
        [TraceFormats.Aws] = new AwsExtractor(),
        [TraceFormats.Gcp] = new GcpExtractor(),
        [TraceFormats.Instana] = new InstanaExtractor(),
    }.ToFrozenDictionary(StringComparer.Ordinal);

    public static TraceContext? Extract(string format, TraceHeaders headers)
    {
        var extractor = _extractors[format];
        if (!HasAny(extractor.Headers, headers) || extractor.Read(headers) is not { } context)
        {
            return null;
        }

        context.TraceIdOriginalSize = context.TraceId?.Length;
        context.TraceId = TraceIds.ToSize(context.TraceId, TraceIds.TraceIdSize);
        context.SpanId = TraceIds.ToSize(context.SpanId, TraceIds.SpanIdSize);
        context.ParentId = TraceIds.ToSize(context.ParentId, TraceIds.SpanIdSize);
        return context;
    }

    private static bool HasAny(IReadOnlyList<string> names, TraceHeaders headers)
    {
        foreach (var name in names)
        {
            if (headers.Has(name))
            {
                return true;
            }
        }

        return false;
    }
}

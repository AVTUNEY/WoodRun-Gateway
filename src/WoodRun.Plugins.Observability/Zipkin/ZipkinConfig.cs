using WoodRun.Pdk.Queues;
using WoodRun.Pdk.Tracing;

namespace WoodRun.Plugins.Observability.Zipkin;

internal sealed record ZipkinConfig
{
    public const string MethodPathSpanName = "method_path";
    public const string TagsFlavor = "tags";
    public const string AnnotationsFlavor = "annotations";

    public string LocalServiceName { get; init; } = "woodrun";

    public string? HttpEndpoint { get; init; }

    public double SampleRatio { get; init; } = 0.001;

    public string? DefaultServiceName { get; init; }

    public bool IncludeCredential { get; init; } = true;

    public int TraceidByteCount { get; init; } = 16;

    public string? HeaderType { get; init; } = TraceFormats.Preserve;

    public string? DefaultHeaderType { get; init; } = TraceFormats.B3;

    public string TagsHeader { get; init; } = "Zipkin-Tags";

    public IReadOnlyList<ZipkinStaticTag>? StaticTags { get; init; }

    public string HttpSpanName { get; init; } = "method";

    public double ConnectTimeout { get; init; } = 2000;

    public double SendTimeout { get; init; } = 5000;

    public double ReadTimeout { get; init; } = 5000;

    public string? HttpResponseHeaderForTraceid { get; init; }

    public string PhaseDurationFlavor { get; init; } = AnnotationsFlavor;

    public QueueSettings Queue { get; init; } = new();

    public PropagationSettings Propagation { get; init; } = new() { DefaultFormat = TraceFormats.B3 };

    public bool HasAnnotations => PhaseDurationFlavor == AnnotationsFlavor;

    public bool HasDurationTags => PhaseDurationFlavor == TagsFlavor;

    public PropagationSettings EffectivePropagation()
    {
        var settings = Propagation;
        if (settings is { Extract: null, Clear: null, Inject: null } && DefaultHeaderType is { } defaultFormat)
        {
            settings = settings with { DefaultFormat = defaultFormat };
        }

        return settings.WithHeaderType(HeaderType);
    }
}

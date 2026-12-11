using WoodRun.Pdk.Tracing;

namespace WoodRun.Plugins.Observability.Zipkin;

internal sealed class ZipkinSpan(string kind, long timestamp, bool shouldSample, byte[] traceId, byte[] spanId, byte[]? parentId)
{
    public const string Server = "SERVER";
    public const string Client = "CLIENT";

    private const string InvalidDuration = "invalid span duration";

    private Dictionary<string, string>? _tags;
    private List<ZipkinAnnotation>? _annotations;

    public string Kind { get; } = kind;

    public string Name { get; set; } = "";

    public byte[] TraceId { get; } = traceId;

    public byte[] SpanId { get; } = spanId;

    public byte[]? ParentId { get; } = parentId;

    public long Timestamp { get; } = timestamp;

    public long? Duration { get; private set; }

    public bool ShouldSample { get; } = shouldSample;

    public IReadOnlyList<KeyValuePair<string, string>>? Baggage { get; init; }

    public string? ServiceName { get; set; }

    public string? Ip { get; set; }

    public int? Port { get; set; }

    public IReadOnlyDictionary<string, string>? Tags => _tags;

    public IReadOnlyList<ZipkinAnnotation>? Annotations => _annotations;

    public ZipkinSpan NewChild(string childKind, long childTimestamp) =>
        new(childKind, childTimestamp, ShouldSample, TraceId, TraceIds.NewSpanId(), SpanId) { Baggage = Baggage };

    public void Finish(long finishTimestamp)
    {
        var duration = finishTimestamp - Timestamp;
        if (Duration is not null || duration < 0)
        {
            throw new InvalidOperationException(InvalidDuration);
        }

        Duration = duration;
    }

    public void SetTag(string key, string? value)
    {
        if (value is null)
        {
            _tags?.Remove(key);
            return;
        }

        (_tags ??= new Dictionary<string, string>(StringComparer.Ordinal))[key] = value;
    }

    public void Annotate(string value, long annotationTimestamp) =>
        (_annotations ??= []).Add(new ZipkinAnnotation(value, annotationTimestamp));
}

namespace WoodRun.Pdk.Tracing;

public sealed class TraceContext
{
    public byte[]? TraceId { get; set; }

    public byte[]? SpanId { get; set; }

    public byte[]? ParentId { get; set; }

    public bool? ShouldSample { get; set; }

    public string? Flags { get; set; }

    public int? W3cFlags { get; set; }

    public bool ReuseSpanId { get; set; }

    public bool SingleHeader { get; set; }

    public int? TraceIdOriginalSize { get; set; }

    public IReadOnlyList<KeyValuePair<string, string>>? Baggage { get; set; }

    public bool IsEmpty => TraceId is null && SpanId is null && ParentId is null && ShouldSample is null
        && Flags is null && W3cFlags is null && !ReuseSpanId && !SingleHeader && Baggage is null;

    public TraceContext Copy() => (TraceContext)MemberwiseClone();
}

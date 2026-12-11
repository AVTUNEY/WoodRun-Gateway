namespace WoodRun.Pdk.Tracing.Instrumentation;

public sealed class GatewaySpan(string name, int kind, byte[] id, byte[]? parentId, long started) : IDisposable
{
    private List<SpanTag>? _attributes;

    public string Name { get; } = name;

    public int Kind { get; } = kind;

    public byte[] Id { get; } = id;

    public byte[]? ParentId { get; internal set; } = parentId;

    public long Started { get; } = started;

    public long Ended { get; private set; }

    public IReadOnlyList<SpanTag> Attributes => _attributes is { } attributes ? attributes : [];

    public string? Error { get; set; }

    public bool Failed { get; set; }

    public void Set(string key, string? text)
    {
        if (text is not null)
        {
            (_attributes ??= []).Add(new(key, text, 0));
        }
    }

    public void Set(string key, long value) => (_attributes ??= []).Add(new(key, null, value));

    internal void Finish(long nanos) => Ended = Math.Max(Started, nanos);

    public void Dispose() => Finish(RequestSpans.Now());
}

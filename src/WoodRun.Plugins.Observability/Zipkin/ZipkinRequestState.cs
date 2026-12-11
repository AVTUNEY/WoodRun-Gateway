namespace WoodRun.Plugins.Observability.Zipkin;

internal sealed class ZipkinRequestState(ZipkinSpan requestSpan, string spanName, string? spanPath)
{
    private const string ProxySuffix = " (proxy)";

    public ZipkinSpan RequestSpan { get; } = requestSpan;

    public ZipkinSpan? ProxySpan { get; private set; }

    public bool HeaderFilterFinished { get; set; }

    public ZipkinSpan ProxySpanAt(long timestamp) => ProxySpan ??= RequestSpan.NewChild(ZipkinSpan.Client, timestamp);

    public void NameSpans()
    {
        RequestSpan.Name = spanPath is null ? spanName : string.Concat(spanName, " ", spanPath);
        ProxySpan?.Name = string.Concat(RequestSpan.Name, ProxySuffix);
    }
}

using WoodRun.Pdk.Tracing;

namespace WoodRun.Plugins.Observability.Zipkin;

internal sealed class ZipkinRuntime(PropagationLog propagation, ZipkinRequestSpans spans, ZipkinSpanFinisher finisher, TimeProvider time, string streamStateKey)
{
    public PropagationLog Propagation { get; } = propagation;

    public ZipkinRequestSpans Spans { get; } = spans;

    public ZipkinSpanFinisher Finisher { get; } = finisher;

    public string StreamStateKey { get; } = streamStateKey;

    public long Now() => time.GetUtcNow().ToUnixTimeMilliseconds() * ZipkinRequestSpans.MicrosecondsPerMillisecond;
}

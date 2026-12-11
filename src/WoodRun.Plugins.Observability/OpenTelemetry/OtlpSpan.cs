using WoodRun.Pdk.Tracing;
using WoodRun.Pdk.Tracing.Instrumentation;

namespace WoodRun.Plugins.Observability.OpenTelemetry;

internal sealed class OtlpSpan
{
    private readonly OtlpMessage _message = new();
    private readonly OtlpAttributes _attributes = new();

    public void Write(OtlpMessage spans, byte[] traceId, GatewaySpan span)
    {
        _message.Reset();
        _message.Bytes(1, TraceIds.ToSize(traceId, TraceIds.TraceIdSize));
        _message.Bytes(2, span.Id);
        if (span.ParentId is { } parent)
        {
            _message.Bytes(4, TraceIds.ToSize(parent, TraceIds.SpanIdSize));
        }

        _message.Text(5, span.Name);
        _message.Integer(6, span.Kind);
        _message.Fixed(7, span.Started);
        _message.Fixed(8, span.Ended);
        foreach (var tag in span.Attributes)
        {
            _attributes.Write(_message, 9, tag);
        }

        if (span.Error is { } error)
        {
            var entry = new OtlpMessage();
            entry.Fixed(1, span.Ended);
            entry.Text(2, "exception");
            _attributes.Write(entry, 3, new("exception.message", error, 0));
            _message.Message(11, entry);
        }

        if (span.Failed)
        {
            var status = new OtlpMessage();
            status.Integer(3, 2);
            _message.Message(15, status);
        }

        spans.Message(2, _message);
    }
}

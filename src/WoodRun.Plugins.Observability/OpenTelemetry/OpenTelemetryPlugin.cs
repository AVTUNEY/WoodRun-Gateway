using WoodRun.Pdk.Context;
using WoodRun.Pdk.Plugins;
using WoodRun.Pdk.Tracing;

namespace WoodRun.Plugins.Observability.OpenTelemetry;

internal sealed class OpenTelemetryPlugin(OpenTelemetryConfig config, PropagationLog log) : IPluginHandler, IAccessPhase, IHeaderFilterPhase
{
    private const string TraceIdSerializeKey = "trace_id";

    private readonly PropagationSettings _propagation = config.Propagation.WithHeaderType(config.HeaderType);

    public OpenTelemetryConfig Config { get; } = config;

    public ValueTask AccessAsync(PluginContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (Config.TracesEndpoint is null)
        {
            return ValueTask.CompletedTask;
        }

        var extraction = TracePropagation.Extract(_propagation, context.Request.Headers, log.Warn);
        var traced = extraction.Context;
        if (context.Spans is { } spans)
        {
            spans.Propagate(traced, Config.SamplingRate);
        }
        else
        {
            traced.TraceId ??= TraceIds.NewTraceId();
            traced.ParentId = traced.SpanId ?? traced.ParentId;
            traced.SpanId = TraceIds.NewSpanId();
            traced.ShouldSample = false;
        }

        TracePropagation.Clear(_propagation, context.ServiceRequest);
        if (TracePropagation.Inject(_propagation, extraction, context.ServiceRequest, log.Error) is { } formats)
        {
            context.SetSerializeValue(TraceIdSerializeKey, formats);
        }

        context.SetPluginState(this, traced.TraceId);
        return ValueTask.CompletedTask;
    }

    public void HeaderFilter(PluginContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (Config.TracesEndpoint is null || Config.HttpResponseHeaderForTraceid is not { } header)
        {
            return;
        }

        if ((context.GetPluginState<byte[]>(this) ?? context.Spans?.TraceId) is { } traceId)
        {
            context.Response.AddHeader(header, TraceIds.ToHex(traceId));
        }
    }
}

using WoodRun.Pdk.Context;
using WoodRun.Pdk.Plugins;
using WoodRun.Pdk.Streams;
using WoodRun.Pdk.Tracing;

namespace WoodRun.Plugins.Observability.Zipkin;

internal sealed class ZipkinPlugin(ZipkinConfig config, ZipkinRuntime runtime) : IPluginHandler, IAccessPhase, IHeaderFilterPhase, ILogPhase, IPrereadPhase, IStreamLogPhase
{
    private const string TraceIdSerializeKey = "trace_id";
    private const string HeaderFilterStart = "khs";
    private const string PrereadStart = "kps";

    private readonly PropagationSettings _propagation = config.EffectivePropagation();

    public ZipkinConfig Config { get; } = config;

    public ValueTask AccessAsync(PluginContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var extraction = TracePropagation.Extract(_propagation, context.Request.Headers, runtime.Propagation.Warn);
        var state = State(context, extraction.Context);
        var proxy = state.ProxySpanAt(Microseconds(context.Log.Phases.AccessStart) ?? runtime.Now());
        TracePropagation.Clear(_propagation, context.ServiceRequest);
        if (TracePropagation.Inject(_propagation, ZipkinInjection.From(extraction, proxy), context.ServiceRequest, runtime.Propagation.Error) is { } formats)
        {
            context.SetSerializeValue(TraceIdSerializeKey, formats);
        }

        return ValueTask.CompletedTask;
    }

    public void HeaderFilter(PluginContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var state = State(context, null);
        var start = Microseconds(context.Log.Phases.HeaderFilterStart) ?? runtime.Now();
        var proxy = state.ProxySpanAt(start);
        if (Config.HasAnnotations)
        {
            proxy.Annotate(HeaderFilterStart, start);
        }

        if (Config.HttpResponseHeaderForTraceid is { } header)
        {
            context.Response.AddHeader(header, TraceIds.ToHex(proxy.TraceId));
        }
    }

    public void Log(PluginContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (Config.HttpEndpoint is null)
        {
            return;
        }

        var now = runtime.Now();
        var log = context.Log;
        var input = new ZipkinLogInput(State(context, null), log.Phases, log.Tries, context.Route, context.Service, context.Consumer, context.Credential, context.Response.Status);
        runtime.Finisher.Finish(input, now);
    }

    public ValueTask PrereadAsync(StreamContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var start = Microseconds(context.Log.Phases.PrereadStart) ?? runtime.Now();
        var proxy = State(context).ProxySpanAt(start);
        if (Config.HasAnnotations)
        {
            proxy.Annotate(PrereadStart, start);
        }

        return ValueTask.CompletedTask;
    }

    public void Log(StreamContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (Config.HttpEndpoint is null)
        {
            return;
        }

        var now = runtime.Now();
        var log = context.Log;
        var input = new ZipkinLogInput(State(context), log.Phases, log.Tries, context.Route, context.Service, context.Consumer, context.Credential, null);
        runtime.Finisher.Finish(input, now);
    }

    private ZipkinRequestState State(PluginContext context, TraceContext? extracted)
    {
        if (context.GetPluginState<ZipkinRequestState>(this) is { } existing)
        {
            return existing;
        }

        extracted ??= TracePropagation.Extract(_propagation, context.Request.Headers, runtime.Propagation.Warn).Context;
        var state = runtime.Spans.ForHttp(context, extracted);
        context.SetPluginState(this, state);
        return state;
    }

    private ZipkinRequestState State(StreamContext context)
    {
        if (context.Shared.TryGetValue(runtime.StreamStateKey, out var existing) && existing is ZipkinRequestState state)
        {
            return state;
        }

        state = runtime.Spans.ForStream(context);
        context.Shared[runtime.StreamStateKey] = state;
        return state;
    }

    private static long? Microseconds(long? milliseconds) => milliseconds * ZipkinRequestSpans.MicrosecondsPerMillisecond;
}

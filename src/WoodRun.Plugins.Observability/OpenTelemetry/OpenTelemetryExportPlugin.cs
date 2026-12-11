using WoodRun.Pdk.Context;
using WoodRun.Pdk.Plugins;
using WoodRun.Pdk.Queues;
using WoodRun.Pdk.Tracing;

namespace WoodRun.Plugins.Observability.OpenTelemetry;

internal sealed class OpenTelemetryExportPlugin(OpenTelemetryPlugin propagation, OtlpResource resources, QueueRegistry queues,
    string queueName, BatchHandler<OtlpEntry> send, PropagationLog log) : IPluginHandler, IAccessPhase, IHeaderFilterPhase, ILogPhase
{
    public ValueTask AccessAsync(PluginContext context) => propagation.AccessAsync(context);

    public void HeaderFilter(PluginContext context) => propagation.HeaderFilter(context);

    public void Log(PluginContext context)
    {
        if (context.Spans is not { Sampled: true } spans)
        {
            return;
        }

        spans.Finish(context);
        var resource = resources.For(context, log);
        foreach (var span in spans.Completed)
        {
            if (span.Ended != 0 && queues.Enqueue(queueName, propagation.Config.Queue, send, new OtlpEntry(resource, spans.TraceId, span)) is { } error)
            {
                log.Error(error);
            }
        }
    }
}

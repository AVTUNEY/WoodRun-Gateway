using WoodRun.Pdk.Context;
using WoodRun.Pdk.Plugins;
using WoodRun.Pdk.Streams;

namespace WoodRun.Plugins.Observability.Statsd;

internal sealed class StatsdPlugin(StatsdStatusFilter statusFilter, MetricsQueue? queue) : IPluginHandler, ILogPhase, IStreamLogPhase
{
    public void Log(PluginContext context)
    {
        if (queue is not null && statusFilter.Allows(context.Http.Response.StatusCode))
        {
            queue.Enqueue(MetricsLogEntries.FromContext(context));
        }
    }

    public void Log(StreamContext context)
    {
        if (queue is not null && statusFilter.Allows(context.Status))
        {
            queue.Enqueue(MetricsLogEntries.FromStream(context));
        }
    }
}

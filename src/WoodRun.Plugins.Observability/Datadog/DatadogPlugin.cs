using WoodRun.Pdk.Context;
using WoodRun.Pdk.Plugins;
using WoodRun.Pdk.Streams;

namespace WoodRun.Plugins.Observability.Datadog;

internal sealed class DatadogPlugin(MetricsQueue queue) : IPluginHandler, ILogPhase, IStreamLogPhase
{
    public void Log(PluginContext context) => queue.Enqueue(MetricsLogEntries.FromContext(context));

    public void Log(StreamContext context) => queue.Enqueue(MetricsLogEntries.FromStream(context));
}

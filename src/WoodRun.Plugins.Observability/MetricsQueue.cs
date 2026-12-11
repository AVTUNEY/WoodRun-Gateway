using Microsoft.Extensions.Logging;
using WoodRun.Pdk.Queues;

namespace WoodRun.Plugins.Observability;

internal sealed class MetricsQueue(QueueRegistry queues, string name, QueueSettings settings, BatchHandler<MetricsLogEntry> handler, string target, ILogger logger)
{
    public void Enqueue(MetricsLogEntry entry)
    {
        if (queues.Enqueue(name, settings, handler, entry) is { } error)
        {
            MetricsLog.EnqueueFailed(logger, target, error);
        }
    }
}

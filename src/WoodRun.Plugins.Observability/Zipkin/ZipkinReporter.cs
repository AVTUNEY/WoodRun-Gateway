using WoodRun.Pdk.Queues;

namespace WoodRun.Plugins.Observability.Zipkin;

internal sealed class ZipkinReporter(QueueRegistry queues, string queueName, QueueSettings settings, BatchHandler<ZipkinSpan> handler, ZipkinLog log)
{
    public void Report(ZipkinSpan span)
    {
        if (!span.ShouldSample)
        {
            return;
        }

        if (queues.Enqueue(queueName, settings, handler, span) is { } error)
        {
            log.EnqueueFailed(error);
        }
    }
}

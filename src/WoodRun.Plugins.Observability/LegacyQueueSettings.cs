using WoodRun.Pdk.Queues;

namespace WoodRun.Plugins.Observability;

internal static class LegacyQueueSettings
{
    private const int DefaultQueueSize = 1;
    private const double DefaultFlushTimeout = 2;

    public static QueueSettings Apply(QueueSettings queue, int? queueSize, double? flushTimeout)
    {
        var settings = queue;
        if (queueSize is { } size && size != DefaultQueueSize)
        {
            settings = settings with { MaxBatchSize = size };
        }

        if (flushTimeout is { } flush && flush != DefaultFlushTimeout)
        {
            settings = settings with { MaxCoalescingDelay = flush };
        }

        return settings;
    }
}

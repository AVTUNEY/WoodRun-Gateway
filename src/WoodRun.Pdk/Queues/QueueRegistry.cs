using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace WoodRun.Pdk.Queues;

public sealed class QueueRegistry(TimeProvider time, ILogger logger)
{
    private readonly ConcurrentDictionary<string, object> _queues = new(StringComparer.Ordinal);

    public string? Enqueue<T>(string name, QueueSettings settings, BatchHandler<T> handler, T entry)
    {
        ArgumentNullException.ThrowIfNull(name);
        var queue = (BatchQueue<T>)_queues.GetOrAdd(name, static (key, state) =>
            new BatchQueue<T>(key, state.Settings, state.Handler, state.Time, state.Logger), (Settings: settings, Handler: handler, Time: time, Logger: logger));
        return queue.Enqueue(entry, handler);
    }
}

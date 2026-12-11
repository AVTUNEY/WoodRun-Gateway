using System.Collections.Concurrent;
using WoodRun.Core.Counters;

namespace WoodRun.Plugins.Traffic.Tests.ResponseRatelimiting;

internal sealed class ResponseRatelimitingClusterCounters : IClusterCounters
{
    private const string MissingTable = "relation \"response_ratelimiting_metrics\" does not exist";

    private readonly ConcurrentDictionary<ClusterCounterKey, long> _values = new();

    public bool TableDropped { get; set; }

    public IReadOnlyCollection<ClusterCounterKey> Keys => [.. _values.Keys];

    public Task<long> UsageAsync(ClusterCounterKey key, CancellationToken cancellationToken)
    {
        ThrowWhenDropped();
        return Task.FromResult(Math.Max(_values.GetValueOrDefault(Normalize(key)), 0));
    }

    public Task IncrementAsync(IReadOnlyList<ClusterCounterKey> keys, long value, CancellationToken cancellationToken)
    {
        ThrowWhenDropped();
        foreach (var key in keys)
        {
            _values.AddOrUpdate(Normalize(key), value, (_, existing) => existing + value);
        }

        return Task.CompletedTask;
    }

    private static ClusterCounterKey Normalize(ClusterCounterKey key) => key with { ExpirationSeconds = 0 };

    private void ThrowWhenDropped()
    {
        if (TableDropped)
        {
            throw new IOException(MissingTable);
        }
    }
}

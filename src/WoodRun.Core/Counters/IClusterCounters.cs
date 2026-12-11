namespace WoodRun.Core.Counters;

public interface IClusterCounters
{
    Task<long> UsageAsync(ClusterCounterKey key, CancellationToken cancellationToken);

    Task IncrementAsync(IReadOnlyList<ClusterCounterKey> keys, long value, CancellationToken cancellationToken);
}

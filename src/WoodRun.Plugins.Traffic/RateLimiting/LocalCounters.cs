using System.Collections.Concurrent;

namespace WoodRun.Plugins.Traffic.RateLimiting;

internal sealed class LocalCounters(TimeProvider time)
{
    private const int SweepInterval = 4096;

    private readonly ConcurrentDictionary<string, Counter> _counters = new(StringComparer.Ordinal);
    private long _increments;

    public long Get(string key)
    {
        var now = time.GetUtcNow().ToUnixTimeMilliseconds();
        return _counters.TryGetValue(key, out var counter) && counter.ExpiresAt > now ? Interlocked.Read(ref counter.Value) : 0;
    }

    public void Increment(string key, long value, long ttlSeconds)
    {
        var now = time.GetUtcNow().ToUnixTimeMilliseconds();
        var counter = _counters.AddOrUpdate(
            key,
            static (_, state) => new Counter(state.Now + (state.Ttl * 1000)),
            static (_, existing, state) => existing.ExpiresAt > state.Now ? existing : new Counter(state.Now + (state.Ttl * 1000)),
            (Now: now, Ttl: ttlSeconds));
        Interlocked.Add(ref counter.Value, value);
        if (Interlocked.Increment(ref _increments) % SweepInterval == 0)
        {
            Sweep(now);
        }
    }

    private void Sweep(long now)
    {
        foreach (var (key, counter) in _counters)
        {
            if (counter.ExpiresAt <= now)
            {
                _counters.TryRemove(new KeyValuePair<string, Counter>(key, counter));
            }
        }
    }

    private sealed class Counter(long expiresAt)
    {
        public long Value;

        public long ExpiresAt { get; } = expiresAt;
    }
}

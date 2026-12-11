using System.Collections.Concurrent;

namespace WoodRun.Plugins.Traffic.BotDetection;

internal sealed class BotDetectionCache(BotDetectionRules rules, int capacity = BotDetectionCache.DefaultCapacity)
{
    public const int DefaultCapacity = 10_000;

    private const int EvictionBatchDivisor = 10;

    private readonly ConcurrentDictionary<string, Entry> _entries = new(StringComparer.Ordinal);
    private long _clock;
    private int _evicting;

    public int Count => _entries.Count;

    public BotDetectionMatch Examine(string userAgent)
    {
        var now = Interlocked.Increment(ref _clock);
        if (_entries.TryGetValue(userAgent, out var cached))
        {
            Volatile.Write(ref cached.LastUsed, now);
            return cached.Match;
        }

        var match = rules.Examine(userAgent);
        _entries[userAgent] = new Entry(match, now);
        if (_entries.Count > capacity)
        {
            EvictLeastRecentlyUsed();
        }

        return match;
    }

    private void EvictLeastRecentlyUsed()
    {
        if (Interlocked.Exchange(ref _evicting, 1) == 1)
        {
            return;
        }

        try
        {
            var lastUses = _entries.Values.Select(static entry => Volatile.Read(ref entry.LastUsed)).Order().ToArray();
            var excess = lastUses.Length - capacity + Math.Max(1, capacity / EvictionBatchDivisor);
            if (excess > 0)
            {
                RemoveUsedBefore(lastUses[Math.Min(excess, lastUses.Length - 1)]);
            }
        }
        finally
        {
            Volatile.Write(ref _evicting, 0);
        }
    }

    private void RemoveUsedBefore(long threshold)
    {
        foreach (var (userAgent, entry) in _entries)
        {
            if (Volatile.Read(ref entry.LastUsed) < threshold)
            {
                _entries.TryRemove(new KeyValuePair<string, Entry>(userAgent, entry));
            }
        }
    }

    private sealed class Entry(BotDetectionMatch match, long lastUsed)
    {
        public long LastUsed = lastUsed;

        public BotDetectionMatch Match { get; } = match;
    }
}

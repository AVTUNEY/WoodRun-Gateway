using System.Collections.Concurrent;

namespace WoodRun.Plugins.Traffic.ProxyCache;

internal sealed class ProxyCacheStore(TimeProvider time)
{
    private readonly ConcurrentDictionary<string, (CachedResponse Response, long ExpiresAt)> _entries = new(StringComparer.Ordinal);

    public CachedResponse? Fetch(string key)
    {
        if (!_entries.TryGetValue(key, out var entry))
        {
            return null;
        }

        if (entry.ExpiresAt > time.GetUtcNow().ToUnixTimeMilliseconds())
        {
            return entry.Response;
        }

        _entries.TryRemove(new KeyValuePair<string, (CachedResponse, long)>(key, entry));
        return null;
    }

    public void Store(string key, CachedResponse response, double ttlSeconds) =>
        _entries[key] = (response, time.GetUtcNow().ToUnixTimeMilliseconds() + (long)(ttlSeconds * 1000));

    public void Purge(string key) => _entries.TryRemove(key, out _);

    public void Flush() => _entries.Clear();
}

using System.Collections.Concurrent;

namespace WoodRun.Plugins.Traffic.Acme;

internal sealed class AcmeCache(TimeProvider time)
{
    public const double DefaultTtl = 3600;
    public const double DefaultNegativeTtl = 5;

    private const string KeyPrefix = AcmeStorageEntitySchema.Name + ":";

    private readonly ConcurrentDictionary<string, AcmeCacheEntry> _entries = new(StringComparer.Ordinal);

    public async Task<AcmeCached<T>> GetAsync<T>(string key, IAcmeStorage storage, Func<string, AcmeCached<T>> deserialize, CancellationToken cancellationToken)
        where T : class
    {
        var cacheKey = KeyPrefix + key;
        if (_entries.TryGetValue(cacheKey, out var entry) && entry.ExpiresAt > time.GetUtcNow())
        {
            return new AcmeCached<T>(entry.Value as T, null);
        }

        var read = await storage.GetAsync(key, cancellationToken);
        if (read.Error is { } error)
        {
            return AcmeCached<T>.Failed(error);
        }

        if (read.Value is not { } text)
        {
            _entries[cacheKey] = new AcmeCacheEntry(null, time.GetUtcNow().AddSeconds(DefaultNegativeTtl));
            return AcmeCached<T>.Missing;
        }

        var value = deserialize(text);
        if (value.Error is null)
        {
            _entries[cacheKey] = new AcmeCacheEntry(value.Value, time.GetUtcNow().AddSeconds(DefaultTtl));
        }

        return value;
    }

    public T? Stale<T>(string key)
        where T : class => _entries.TryGetValue(KeyPrefix + key, out var entry) ? entry.Value as T : null;
}

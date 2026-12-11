using System.Collections.Concurrent;

namespace WoodRun.Plugins.Traffic.Acme;

internal sealed class AcmeShmZone(TimeProvider time)
{
    private const string Exists = "exists";

    private readonly ConcurrentDictionary<string, AcmeShmEntry> _entries = new(StringComparer.Ordinal);
    private readonly Lock _writeLock = new();

    public string? Add(string key, string value, double? ttl)
    {
        lock (_writeLock)
        {
            if (Get(key) is not null)
            {
                return Exists;
            }

            _entries[key] = Entry(value, ttl);
            return null;
        }
    }

    public void Set(string key, string value, double? ttl)
    {
        lock (_writeLock)
        {
            _entries[key] = Entry(value, ttl);
        }
    }

    public void Delete(string key) => _entries.TryRemove(key, out _);

    public string? Get(string key)
    {
        if (!_entries.TryGetValue(key, out var entry))
        {
            return null;
        }

        if (entry.ExpiresAt is { } expiresAt && expiresAt <= time.GetUtcNow())
        {
            _entries.TryRemove(new KeyValuePair<string, AcmeShmEntry>(key, entry));
            return null;
        }

        return entry.Value;
    }

    public IReadOnlyList<string> Keys()
    {
        var now = time.GetUtcNow();
        return [.. _entries.Where(pair => pair.Value.ExpiresAt is not { } expiresAt || expiresAt > now).Select(static pair => pair.Key)];
    }

    private AcmeShmEntry Entry(string value, double? ttl) =>
        new(value, ttl is > 0 ? time.GetUtcNow().AddSeconds(ttl.Value) : null);
}

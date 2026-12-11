using System.Collections.Concurrent;

namespace WoodRun.Plugins.Auth.LdapAuth;

internal sealed class LdapAuthCache
{
    private const int MaximumEntries = 100000;

    private readonly TimeProvider _time;
    private readonly ConcurrentDictionary<string, LdapAuthCacheEntry> _entries = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, LdapAuthCacheEntry>.AlternateLookup<ReadOnlySpan<char>> _entriesBySpan;
    private readonly ConcurrentDictionary<string, Task<LdapAuthCacheEntry?>> _loading = new(StringComparer.Ordinal);

    public LdapAuthCache(TimeProvider time)
    {
        _time = time;
        _entriesBySpan = _entries.GetAlternateLookup<ReadOnlySpan<char>>();
    }

    public LdapAuthCacheEntry? Find(ReadOnlySpan<char> key)
    {
        if (!_entriesBySpan.TryGetValue(key, out var entry))
        {
            return null;
        }

        return _time.GetTimestamp() < entry.ExpiresAt ? entry : null;
    }

    public bool Contains(string key) => Find(key) is not null;

    public async Task<LdapAuthCacheEntry> LoadAsync<TState>(string key, double ttlSeconds, TState state, Func<TState, Task<LdapAuthCacheEntry>> load)
    {
        while (true)
        {
            var completion = new TaskCompletionSource<LdapAuthCacheEntry?>(TaskCreationOptions.RunContinuationsAsynchronously);
            var pending = _loading.GetOrAdd(key, completion.Task);
            if (pending != completion.Task)
            {
                if (await pending is { } loaded)
                {
                    return loaded;
                }

                continue;
            }

            return await LoadOnceAsync(key, ttlSeconds, state, load, completion);
        }
    }

    private async Task<LdapAuthCacheEntry> LoadOnceAsync<TState>(string key, double ttlSeconds, TState state, Func<TState, Task<LdapAuthCacheEntry>> load, TaskCompletionSource<LdapAuthCacheEntry?> completion)
    {
        LdapAuthCacheEntry? entry = null;
        try
        {
            entry = Find(key) ?? Store(key, await load(state), ttlSeconds);
            return entry;
        }
        finally
        {
            _loading.TryRemove(key, out _);
            completion.SetResult(entry);
        }
    }

    private LdapAuthCacheEntry Store(string key, LdapAuthCacheEntry loaded, double ttlSeconds)
    {
        var entry = loaded with { ExpiresAt = ExpiresAt(ttlSeconds) };
        if (_entries.Count >= MaximumEntries)
        {
            Evict();
        }

        _entries[key] = entry;
        return entry;
    }

    private long ExpiresAt(double ttlSeconds) =>
        ttlSeconds == 0 ? long.MaxValue : _time.GetTimestamp() + (long)(ttlSeconds * _time.TimestampFrequency);

    private void Evict()
    {
        var now = _time.GetTimestamp();
        foreach (var (key, entry) in _entries)
        {
            if (entry.ExpiresAt <= now)
            {
                _entries.TryRemove(key, out _);
            }
        }

        if (_entries.Count >= MaximumEntries)
        {
            _entries.Clear();
        }
    }
}

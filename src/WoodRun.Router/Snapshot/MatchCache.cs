using System.Collections.Concurrent;

namespace WoodRun.Router.Snapshot;

internal sealed class MatchCache(int capacity)
{
    private readonly ConcurrentDictionary<string, RouteMatch?> _entries = new(StringComparer.Ordinal);

    public bool TryGet(string key, out RouteMatch? match) => _entries.TryGetValue(key, out match);

    public void Set(string key, RouteMatch? match)
    {
        if (_entries.Count >= capacity)
        {
            _entries.Clear();
        }

        _entries[key] = match;
    }
}

using WoodRun.Core.Snapshots;

namespace WoodRun.Pdk.Plugins;

public sealed class SharedPluginData
{
    private readonly Dictionary<string, object> _values = new(StringComparer.Ordinal);

    internal T GetOrAdd<T>(string key, ConfigSnapshot snapshot, Func<ConfigSnapshot, T> build)
        where T : class
    {
        if (_values.TryGetValue(key, out var existing))
        {
            return (T)existing;
        }

        var value = build(snapshot);
        _values[key] = value;
        return value;
    }
}

using Microsoft.Extensions.Primitives;

namespace WoodRun.Plugins.Transform.RequestTransformer;

internal sealed class HeaderTable
{
    private readonly List<KeyValuePair<string, StringValues>> _entries = [];

    public HeaderTable(IEnumerable<KeyValuePair<string, StringValues>> headers)
    {
        foreach (var (name, values) in headers)
        {
            _entries.Add(new(name.ToLowerInvariant(), values));
        }
    }

    public IReadOnlyList<KeyValuePair<string, StringValues>> Entries => _entries;

    public StringValues? Get(string name)
    {
        var index = IndexOf(name);
        return index < 0 ? (StringValues?)null : _entries[index].Value;
    }

    public void Set(string name, StringValues values)
    {
        var index = IndexOf(name);
        if (index < 0)
        {
            _entries.Add(new(name, values));
            return;
        }

        _entries[index] = new(name, values);
    }

    public bool Remove(string name)
    {
        var index = IndexOf(name);
        if (index < 0)
        {
            return false;
        }

        _entries.RemoveAt(index);
        return true;
    }

    private int IndexOf(string name) =>
        _entries.FindIndex(entry => string.Equals(entry.Key, name, StringComparison.OrdinalIgnoreCase));
}

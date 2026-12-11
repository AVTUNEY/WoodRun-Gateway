using System.Globalization;
using System.Text.Json.Nodes;

namespace WoodRun.Admin.Arguments;

internal sealed class LuaTable
{
    private readonly List<KeyValuePair<object, object>> _entries = [];

    public int Count => _entries.Count;

    public IReadOnlyList<KeyValuePair<object, object>> Entries => _entries;

    public object? this[object key]
    {
        get => IndexOf(key) is var position and >= 0 ? _entries[position].Value : null;
        set => Set(key, value);
    }

    public int Length()
    {
        var length = 0;
        while (this[length + 1] is not null)
        {
            length++;
        }

        return length;
    }

    public void Append(object value) => Set(Length() + 1, value);

    public void Insert(int position, object value)
    {
        var length = Length();
        for (var index = length; index >= position; index--)
        {
            Set(index + 1, this[index]!);
        }

        Set(position, value);
    }

    public void Set(object key, object? value)
    {
        var position = IndexOf(key);
        if (value is null)
        {
            if (position >= 0)
            {
                _entries.RemoveAt(position);
            }

            return;
        }

        if (position >= 0)
        {
            _entries[position] = new(key, value);
        }
        else
        {
            _entries.Add(new(key, value));
        }
    }

    public bool IsSequence() => _entries.Count > 0 && Length() == _entries.Count;

    public JsonNode ToJson()
    {
        if (IsSequence())
        {
            return new JsonArray([.. Enumerable.Range(1, _entries.Count).Select(index => ToJson(this[index]))]);
        }

        var json = new JsonObject();
        foreach (var (key, value) in _entries)
        {
            json[KeyText(key)] = ToJson(value);
        }

        return json;
    }

    public static string KeyText(object key) => key switch
    {
        int index => index.ToString(CultureInfo.InvariantCulture),
        _ => (string)key,
    };

    public static JsonNode? ToJson(object? value) => value switch
    {
        null => null,
        LuaTable table => table.ToJson(),
        JsonNode node => node.DeepClone(),
        LuaNull => null,
        string text => JsonValue.Create(text),
        bool flag => JsonValue.Create(flag),
        double number => JsonValue.Create(number),
        _ => JsonValue.Create(value.ToString()),
    };

    private int IndexOf(object key) => _entries.FindIndex(entry => entry.Key.Equals(key));
}

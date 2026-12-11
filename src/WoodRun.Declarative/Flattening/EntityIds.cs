using System.Text.Json.Nodes;

namespace WoodRun.Declarative.Flattening;

internal sealed class EntityIds
{
    private readonly Dictionary<string, JsonObject> _items = new(StringComparer.Ordinal);
    private readonly List<string> _order = [];

    public IReadOnlyList<string> Order => _order;

    public IEnumerable<JsonObject> Items => _items.Values;

    public bool Contains(string id) => _items.ContainsKey(id);

    public JsonObject? Find(string id) => _items.GetValueOrDefault(id);

    public JsonObject Get(string id) => _items[id];

    public void Add(string id, JsonObject item)
    {
        _items[id] = item;
        _order.Add(id);
    }

    public void Set(string id, JsonObject item) => _items[id] = item;
}

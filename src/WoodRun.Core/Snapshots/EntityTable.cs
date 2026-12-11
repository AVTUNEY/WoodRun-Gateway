using System.Collections.Frozen;
using System.Text.Json;

namespace WoodRun.Core.Snapshots;

public sealed class EntityTable<T> : IEntityTable
    where T : class
{
    private readonly FrozenDictionary<string, EntityRow<T>> _byId;
    private readonly FrozenDictionary<string, EntityRow<T>> _byEndpointKey;

    public EntityTable(string name, string? endpointKey, IEnumerable<EntityRow<T>> rows)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(rows);
        Name = name;
        EndpointKey = endpointKey;
        Rows = [.. rows];
        _byId = Rows.ToFrozenDictionary(static row => row.Id, StringComparer.Ordinal);
        _byEndpointKey = endpointKey is null
            ? FrozenDictionary<string, EntityRow<T>>.Empty
            : Rows.Select(row => (Key: KeyOf(row.Json, endpointKey), Row: row))
                .Where(static pair => pair.Key is not null)
                .DistinctBy(static pair => pair.Key, StringComparer.Ordinal)
                .ToFrozenDictionary(static pair => pair.Key!, static pair => pair.Row, StringComparer.Ordinal);
    }

    public string Name { get; }

    public string? EndpointKey { get; }

    public IReadOnlyList<EntityRow<T>> Rows { get; }

    public int Count => Rows.Count;

    public IEnumerable<T> Items => Rows.Select(static row => row.Entity);

    public IEnumerable<JsonElement> JsonRows => Rows.Select(static row => row.Json);

    public T? FindById(string id) => _byId.GetValueOrDefault(id)?.Entity;

    public T? FindByEndpointKey(string key) => _byEndpointKey.GetValueOrDefault(key)?.Entity;

    public JsonElement? FindJsonById(string id) => _byId.GetValueOrDefault(id)?.Json;

    public JsonElement? FindJsonByEndpointKey(string key) => _byEndpointKey.GetValueOrDefault(key)?.Json;

    private static string? KeyOf(JsonElement json, string endpointKey) =>
        json.TryGetProperty(endpointKey, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}

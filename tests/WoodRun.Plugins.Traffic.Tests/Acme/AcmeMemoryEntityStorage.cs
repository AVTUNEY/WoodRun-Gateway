using System.Text.Json.Nodes;
using WoodRun.Core.Storage;

namespace WoodRun.Plugins.Traffic.Tests.Acme;

internal sealed class AcmeMemoryEntityStorage(TimeProvider time) : IEntityStorage
{
    private readonly Dictionary<string, List<(JsonObject Row, DateTimeOffset? ExpiresAt)>> _tables = new(StringComparer.Ordinal);
    private readonly Lock _lock = new();

    public IReadOnlyList<JsonObject> Rows(string entity)
    {
        lock (_lock)
        {
            return [.. Live(entity).Select(static entry => (JsonObject)entry.Row.DeepClone())];
        }
    }

    public Task<EntityStorageResult> SelectAsync(string entity, string id, CancellationToken cancellationToken) =>
        SelectByFieldAsync(entity, "id", id, cancellationToken);

    public Task<EntityStorageResult> SelectByFieldAsync(string entity, string field, string value, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            var found = Live(entity).FirstOrDefault(entry => entry.Row[field]?.GetValue<string>() == value).Row;
            return Task.FromResult(EntityStorageResult.Found((JsonObject?)found?.DeepClone()));
        }
    }

    public Task<EntityStorageResult> InsertAsync(string entity, JsonObject values, double? ttl, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            var row = (JsonObject)values.DeepClone();
            row["id"] = Guid.NewGuid().ToString();
            Table(entity).Add((row, Expiry(ttl)));
            return Task.FromResult(EntityStorageResult.Found((JsonObject)row.DeepClone()));
        }
    }

    public Task<EntityStorageResult> UpdateAsync(string entity, string id, JsonObject values, double? ttl, CancellationToken cancellationToken) =>
        UpsertByFieldAsync(entity, "id", id, values, ttl, cancellationToken);

    public Task<EntityStorageResult> UpsertByFieldAsync(string entity, string field, string value, JsonObject values, double? ttl, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            var table = Table(entity);
            table.RemoveAll(entry => entry.ExpiresAt <= time.GetUtcNow());
            var index = table.FindIndex(entry => entry.Row[field]?.GetValue<string>() == value);
            var row = index < 0 ? new JsonObject { ["id"] = Guid.NewGuid().ToString(), [field] = value } : table[index].Row;
            foreach (var (name, node) in values)
            {
                row[name] = node?.DeepClone();
            }

            if (index < 0)
            {
                table.Add((row, Expiry(ttl)));
            }
            else
            {
                table[index] = (row, Expiry(ttl));
            }

            return Task.FromResult(EntityStorageResult.Found((JsonObject)row.DeepClone()));
        }
    }

    public Task<EntityStorageResult> DeleteAsync(string entity, string id, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            Table(entity).RemoveAll(entry => entry.Row["id"]?.GetValue<string>() == id);
            return Task.FromResult(EntityStorageResult.Nothing);
        }
    }

    public Task<EntityStoragePage> PageAsync(string entity, int size, string? offset, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            var rows = Live(entity).Select(static entry => (JsonObject)entry.Row.DeepClone()).ToList();
            var start = offset is null ? 0 : int.Parse(offset, System.Globalization.CultureInfo.InvariantCulture);
            var next = start + size < rows.Count ? (start + size).ToString(System.Globalization.CultureInfo.InvariantCulture) : null;
            return Task.FromResult(new EntityStoragePage([.. rows.Skip(start).Take(size)], next, null));
        }
    }

    private List<(JsonObject Row, DateTimeOffset? ExpiresAt)> Table(string entity)
    {
        if (!_tables.TryGetValue(entity, out var table))
        {
            table = [];
            _tables[entity] = table;
        }

        return table;
    }

    private IEnumerable<(JsonObject Row, DateTimeOffset? ExpiresAt)> Live(string entity) =>
        Table(entity).Where(entry => entry.ExpiresAt is not { } expiresAt || expiresAt > time.GetUtcNow());

    private DateTimeOffset? Expiry(double? ttl) => ttl is { } seconds ? time.GetUtcNow().AddSeconds(seconds) : null;
}

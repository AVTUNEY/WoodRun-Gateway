using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Core.Snapshots;
using WoodRun.Core.Storage;

namespace WoodRun.Plugins.Traffic.Acme;

internal sealed class AcmeWoodRunStorage(IEntityStorage? database, ConfigSnapshot snapshot) : IAcmeStorage
{
    private const int PageSize = 100;
    private const string Exists = "exists";
    private const string IdField = "id";
    private const string Entity = AcmeStorageEntitySchema.Name;
    private const string KeyField = AcmeStorageEntitySchema.KeyField;
    private const string ValueField = AcmeStorageEntitySchema.ValueField;

    public async Task<string?> AddAsync(string key, string value, double? ttl, CancellationToken cancellationToken)
    {
        var existing = await GetAsync(key, cancellationToken);
        if (existing.Error is { } error)
        {
            return "error getting key " + error;
        }

        if (existing.Value is not null)
        {
            return Exists;
        }

        if (database is null)
        {
            return Unsupported("create");
        }

        var inserted = await database.InsertAsync(Entity, new JsonObject { [KeyField] = key, [ValueField] = value }, ttl, cancellationToken);
        return inserted.Error;
    }

    public async Task<string?> SetAsync(string key, string value, double? ttl, CancellationToken cancellationToken)
    {
        if (database is null)
        {
            return $"[off] cannot create or update '{Entity}' entities by '{KeyField}' when not using a database";
        }

        var upserted = await database.UpsertByFieldAsync(Entity, KeyField, key, new JsonObject { [ValueField] = value }, ttl, cancellationToken);
        return upserted.Error;
    }

    public async Task<string?> DeleteAsync(string key, CancellationToken cancellationToken)
    {
        var row = await ReadAsync(key, cancellationToken);
        if (row.Error is not null || row.Entity is null)
        {
            return row.Error;
        }

        if (database is null)
        {
            return Unsupported("remove");
        }

        var deleted = await database.DeleteAsync(Entity, row.Entity[IdField]!.GetValue<string>(), cancellationToken);
        return deleted.Error;
    }

    public async Task<AcmeStorageRead> GetAsync(string key, CancellationToken cancellationToken)
    {
        var row = await ReadAsync(key, cancellationToken);
        return row.Error is { } error ? AcmeStorageRead.Failed(error) : AcmeStorageRead.Found(row.Entity?[ValueField]?.GetValue<string>());
    }

    public async Task<AcmeStorageList> ListAsync(string? prefix, CancellationToken cancellationToken)
    {
        var keys = new List<string>();
        if (database is null)
        {
            keys.AddRange(SnapshotRows().Select(static row => Text(row, KeyField)).OfType<string>());
            return AcmeStorageList.Of([.. keys.Where(key => prefix is null || key.StartsWith(prefix, StringComparison.Ordinal))]);
        }

        string? offset = null;
        do
        {
            var page = await database.PageAsync(Entity, PageSize, offset, cancellationToken);
            if (page.Error is { } error)
            {
                return AcmeStorageList.Failed(error);
            }

            keys.AddRange(page.Entities.Select(static row => row[KeyField]?.GetValue<string>()).OfType<string>().Where(key => prefix is null || key.StartsWith(prefix, StringComparison.Ordinal)));
            offset = page.Offset;
        }
        while (offset is not null);

        return AcmeStorageList.Of(keys);
    }

    private async Task<EntityStorageResult> ReadAsync(string key, CancellationToken cancellationToken)
    {
        if (database is not null)
        {
            return await database.SelectByFieldAsync(Entity, KeyField, key, cancellationToken);
        }

        foreach (var row in SnapshotRows())
        {
            if (Text(row, KeyField) == key)
            {
                return EntityStorageResult.Found(JsonObject.Create(row));
            }
        }

        return EntityStorageResult.Nothing;
    }

    private IEnumerable<JsonElement> SnapshotRows() => snapshot.FindTable(Entity)?.JsonRows ?? [];

    private static string? Text(JsonElement row, string field) =>
        row.TryGetProperty(field, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static string Unsupported(string operation) => $"[off] cannot {operation} '{Entity}' entities when not using a database";
}

using System.Text.Json.Nodes;
using WoodRun.Core.Storage;
using WoodRun.Data.Postgres.Dao;
using WoodRun.Data.Postgres.Strategy;

namespace WoodRun.Data.Postgres.Storage;

public sealed class DaoEntityStorage(DaoRegistry daos) : IEntityStorage
{
    private const string IdField = "id";

    public async Task<EntityStorageResult> SelectAsync(string entity, string id, CancellationToken cancellationToken) =>
        Result(await daos[entity].SelectAsync(PrimaryKey(id), DaoOptions.Default, cancellationToken));

    public async Task<EntityStorageResult> SelectByFieldAsync(string entity, string field, string value, CancellationToken cancellationToken) =>
        Result(await daos[entity].SelectByFieldAsync(field, JsonValue.Create(value), DaoOptions.Default, cancellationToken));

    public async Task<EntityStorageResult> InsertAsync(string entity, JsonObject values, double? ttl, CancellationToken cancellationToken) =>
        Result(await daos[entity].InsertAsync(values, DaoOptions.Default with { Ttl = ttl }, cancellationToken));

    public async Task<EntityStorageResult> UpdateAsync(string entity, string id, JsonObject values, double? ttl, CancellationToken cancellationToken) =>
        Result(await daos[entity].UpdateAsync(PrimaryKey(id), values, DaoOptions.Default with { Ttl = ttl }, cancellationToken));

    public async Task<EntityStorageResult> UpsertByFieldAsync(string entity, string field, string value, JsonObject values, double? ttl, CancellationToken cancellationToken) =>
        Result(await daos[entity].UpsertByFieldAsync(field, JsonValue.Create(value), values, DaoOptions.Default with { Ttl = ttl }, cancellationToken));

    public async Task<EntityStoragePage> PageAsync(string entity, int size, string? offset, CancellationToken cancellationToken)
    {
        var page = await daos[entity].PageAsync(size, offset, DaoOptions.Default, cancellationToken);
        return page.Error is { } error
            ? new EntityStoragePage([], null, error.Message)
            : new EntityStoragePage(page.Value?.Entities ?? [], page.Value?.Offset, null);
    }

    public async Task<EntityStorageResult> DeleteAsync(string entity, string id, CancellationToken cancellationToken)
    {
        var deleted = await daos[entity].DeleteAsync(PrimaryKey(id), DaoOptions.Default, cancellationToken);
        return deleted.Error is { } error ? EntityStorageResult.Failed(error.Message) : EntityStorageResult.Nothing;
    }

    private static JsonObject PrimaryKey(string id) => new() { [IdField] = id };

    private static EntityStorageResult Result(DataResult<JsonObject> result) =>
        result.Error is { } error ? EntityStorageResult.Failed(error.Message) : EntityStorageResult.Found(result.Value);
}

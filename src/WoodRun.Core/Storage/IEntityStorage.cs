using System.Text.Json.Nodes;

namespace WoodRun.Core.Storage;

public interface IEntityStorage
{
    Task<EntityStorageResult> SelectAsync(string entity, string id, CancellationToken cancellationToken);

    Task<EntityStorageResult> SelectByFieldAsync(string entity, string field, string value, CancellationToken cancellationToken);

    Task<EntityStorageResult> InsertAsync(string entity, JsonObject values, double? ttl, CancellationToken cancellationToken);

    Task<EntityStorageResult> UpdateAsync(string entity, string id, JsonObject values, double? ttl, CancellationToken cancellationToken);

    Task<EntityStorageResult> UpsertByFieldAsync(string entity, string field, string value, JsonObject values, double? ttl, CancellationToken cancellationToken);

    Task<EntityStorageResult> DeleteAsync(string entity, string id, CancellationToken cancellationToken);

    Task<EntityStoragePage> PageAsync(string entity, int size, string? offset, CancellationToken cancellationToken);
}

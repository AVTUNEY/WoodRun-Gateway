using System.Text.Json.Nodes;
using WoodRun.Data.Postgres.Strategy;
using WoodRun.Schema;

namespace WoodRun.Data.Postgres.Dao;

public interface IEntityDao
{
    EntitySchema Schema { get; }

    string Name { get; }

    Task<DataResult<JsonObject>> SelectAsync(JsonObject primaryKeyOrEntity, DaoOptions options, CancellationToken cancellationToken);

    Task<DataResult<JsonObject>> SelectByFieldAsync(string field, JsonNode value, DaoOptions options, CancellationToken cancellationToken);

    Task<DataResult<JsonObject>> SelectByCacheKeyAsync(string cacheKey, DaoOptions options, CancellationToken cancellationToken);

    string CacheKey(JsonObject entity);

    Task<DataResult<DaoPage>> PageAsync(int? size, string? offset, DaoOptions options, CancellationToken cancellationToken, string? foreignField = null, JsonObject? foreignKey = null);

    Task<DataResult<JsonObject>> InsertAsync(JsonObject entity, DaoOptions options, CancellationToken cancellationToken);

    Task<DataResult<JsonObject>> UpdateAsync(JsonObject primaryKey, JsonObject entity, DaoOptions options, CancellationToken cancellationToken);

    Task<DataResult<JsonObject>> UpdateByFieldAsync(string field, JsonNode value, JsonObject entity, DaoOptions options, CancellationToken cancellationToken);

    Task<DataResult<JsonObject>> UpsertAsync(JsonObject primaryKey, JsonObject entity, DaoOptions options, CancellationToken cancellationToken);

    Task<DataResult<JsonObject>> UpsertByFieldAsync(string field, JsonNode value, JsonObject entity, DaoOptions options, CancellationToken cancellationToken);

    Task<DataResult<bool>> DeleteAsync(JsonObject primaryKey, DaoOptions options, CancellationToken cancellationToken);

    Task<DataResult<bool>> DeleteByFieldAsync(string field, JsonNode value, DaoOptions options, CancellationToken cancellationToken);
}

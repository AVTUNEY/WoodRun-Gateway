using System.Text.Json.Nodes;
using WoodRun.Data.Postgres.Strategy;
using WoodRun.Schema;

namespace WoodRun.Data.Postgres.Dao;

public abstract class EntityDaoDecorator(IEntityDao inner) : IEntityDao
{
    protected IEntityDao Inner { get; } = inner;

    public EntitySchema Schema => Inner.Schema;

    public string Name => Inner.Name;

    public virtual Task<DataResult<JsonObject>> SelectAsync(JsonObject primaryKeyOrEntity, DaoOptions options, CancellationToken cancellationToken) =>
        Inner.SelectAsync(primaryKeyOrEntity, options, cancellationToken);

    public virtual Task<DataResult<JsonObject>> SelectByFieldAsync(string field, JsonNode value, DaoOptions options, CancellationToken cancellationToken) =>
        Inner.SelectByFieldAsync(field, value, options, cancellationToken);

    public virtual Task<DataResult<JsonObject>> SelectByCacheKeyAsync(string cacheKey, DaoOptions options, CancellationToken cancellationToken) =>
        Inner.SelectByCacheKeyAsync(cacheKey, options, cancellationToken);

    public virtual string CacheKey(JsonObject entity) => Inner.CacheKey(entity);

    public virtual Task<DataResult<DaoPage>> PageAsync(int? size, string? offset, DaoOptions options, CancellationToken cancellationToken, string? foreignField = null, JsonObject? foreignKey = null) =>
        Inner.PageAsync(size, offset, options, cancellationToken, foreignField, foreignKey);

    public virtual Task<DataResult<JsonObject>> InsertAsync(JsonObject entity, DaoOptions options, CancellationToken cancellationToken) =>
        Inner.InsertAsync(entity, options, cancellationToken);

    public virtual Task<DataResult<JsonObject>> UpdateAsync(JsonObject primaryKey, JsonObject entity, DaoOptions options, CancellationToken cancellationToken) =>
        Inner.UpdateAsync(primaryKey, entity, options, cancellationToken);

    public virtual Task<DataResult<JsonObject>> UpdateByFieldAsync(string field, JsonNode value, JsonObject entity, DaoOptions options, CancellationToken cancellationToken) =>
        Inner.UpdateByFieldAsync(field, value, entity, options, cancellationToken);

    public virtual Task<DataResult<JsonObject>> UpsertAsync(JsonObject primaryKey, JsonObject entity, DaoOptions options, CancellationToken cancellationToken) =>
        Inner.UpsertAsync(primaryKey, entity, options, cancellationToken);

    public virtual Task<DataResult<JsonObject>> UpsertByFieldAsync(string field, JsonNode value, JsonObject entity, DaoOptions options, CancellationToken cancellationToken) =>
        Inner.UpsertByFieldAsync(field, value, entity, options, cancellationToken);

    public virtual Task<DataResult<bool>> DeleteAsync(JsonObject primaryKey, DaoOptions options, CancellationToken cancellationToken) =>
        Inner.DeleteAsync(primaryKey, options, cancellationToken);

    public virtual Task<DataResult<bool>> DeleteByFieldAsync(string field, JsonNode value, DaoOptions options, CancellationToken cancellationToken) =>
        Inner.DeleteByFieldAsync(field, value, options, cancellationToken);
}

using System.Text.Json.Nodes;
using WoodRun.Data.Postgres.Strategy;
using WoodRun.Schema.Errors;

namespace WoodRun.Data.Postgres.Dao;

internal sealed class EntityWrites(EntityDao dao, PostgresStrategy strategy, WriteChecks checks)
{
    public async Task<DataResult<JsonObject>> UpdateAsync(JsonObject primaryKeyOrEntity, JsonObject entity, DaoOptions options, CancellationToken cancellationToken)
    {
        var primaryKey = dao.Schema.ExtractPrimaryKeyValues(primaryKeyOrEntity);
        if (dao.Schema.ValidatePrimaryKey(primaryKey).Errors is { } invalid)
        {
            return DataResults.Fail<JsonObject>(DaoError.InvalidPrimaryKey((JsonObject)invalid.ToJson()));
        }

        var (toUpdate, existing) = await checks.UpdateAsync(entity, read => dao.SelectAsync(primaryKey, read, cancellationToken), DaoError.NotFound(primaryKey), options, cancellationToken);
        if (toUpdate.Error is not null)
        {
            return toUpdate;
        }

        var row = await dao.RowAsync(strategy.UpdateAsync(primaryKey, toUpdate.Value!, dao.StrategyOptions(options), cancellationToken), options);
        dao.Publish(EntityChange.Update, row.Value, existing);
        return row;
    }

    public async Task<DataResult<JsonObject>> UpdateByFieldAsync(string field, JsonNode value, JsonObject entity, DaoOptions options, CancellationToken cancellationToken)
    {
        if (dao.ValidateUnique(field, value, options) is { } invalid)
        {
            return DataResults.Fail<JsonObject>(invalid);
        }

        var notFound = DaoError.NotFoundByField(new JsonObject { [field] = value.DeepClone() });
        var (toUpdate, existing) = await checks.UpdateAsync(entity, read => dao.SelectByFieldAsync(field, value, read, cancellationToken), notFound, options, cancellationToken);
        if (toUpdate.Error is not null)
        {
            return toUpdate;
        }

        var row = await dao.RowAsync(strategy.UpdateByFieldAsync(field, value, toUpdate.Value!, dao.StrategyOptions(options), cancellationToken), options);
        dao.Publish(EntityChange.Update, row.Value, existing);
        return row;
    }

    public async Task<DataResult<JsonObject>> UpsertAsync(JsonObject primaryKeyOrEntity, JsonObject entity, DaoOptions options, CancellationToken cancellationToken)
    {
        var primaryKey = dao.Schema.ExtractPrimaryKeyValues(primaryKeyOrEntity);
        if (dao.Schema.ValidatePrimaryKey(primaryKey).Errors is { } invalid)
        {
            return DataResults.Fail<JsonObject>(DaoError.InvalidPrimaryKey((JsonObject)invalid.ToJson()));
        }

        var (toUpsert, existing) = await checks.UpsertAsync(entity, read => dao.SelectAsync(primaryKey, read, cancellationToken), [], options, cancellationToken);
        if (toUpsert.Error is not null)
        {
            return toUpsert;
        }

        var row = await dao.RowAsync(strategy.UpsertAsync(primaryKey, toUpsert.Value!, dao.StrategyOptions(options), cancellationToken), options);
        dao.Publish(existing is null ? EntityChange.Create : EntityChange.Update, row.Value, existing);
        return row;
    }

    public async Task<DataResult<JsonObject>> UpsertByFieldAsync(string field, JsonNode value, JsonObject entity, DaoOptions options, CancellationToken cancellationToken)
    {
        if (dao.ValidateUnique(field, value, options) is { } invalid)
        {
            return DataResults.Fail<JsonObject>(invalid);
        }

        var key = new JsonObject { [field] = value.DeepClone() };
        var (toUpsert, existing) = await checks.UpsertAsync(entity, read => dao.SelectByFieldAsync(field, value, read, cancellationToken), key, options, cancellationToken);
        if (toUpsert.Error is not null)
        {
            return toUpsert;
        }

        toUpsert.Value!.Remove(field);
        var row = await dao.RowAsync(strategy.UpsertByFieldAsync(field, value, toUpsert.Value, dao.StrategyOptions(options), cancellationToken), options);
        dao.Publish(existing is null ? EntityChange.Create : EntityChange.Update, row.Value, existing);
        return row;
    }

    public async Task<DataResult<bool>> DeleteAsync(JsonObject primaryKeyOrEntity, DaoOptions options, CancellationToken cancellationToken)
    {
        var primaryKey = dao.Schema.ExtractPrimaryKeyValues(primaryKeyOrEntity);
        var existing = await dao.SelectAsync(primaryKey, options with { ShowWorkspaceId = true }, cancellationToken);
        if (existing.Error is { } error)
        {
            return DataResults.Fail<bool>(error);
        }

        return existing.Value is null
            ? DataResults.Ok(true)
            : Deleted(await strategy.DeleteAsync(primaryKey, dao.StrategyOptions(options), cancellationToken), existing.Value, options);
    }

    public async Task<DataResult<bool>> DeleteByFieldAsync(string field, JsonNode value, DaoOptions options, CancellationToken cancellationToken)
    {
        var existing = await dao.SelectByFieldAsync(field, value, options with { ShowWorkspaceId = true }, cancellationToken);
        if (existing.Error is { } error)
        {
            return DataResults.Fail<bool>(error);
        }

        return existing.Value is null
            ? DataResults.Ok(true)
            : Deleted(await strategy.DeleteByFieldAsync(field, value, dao.StrategyOptions(options), cancellationToken), existing.Value, options);
    }

    private DataResult<bool> Deleted(DataResult<bool> result, JsonObject entity, DaoOptions options)
    {
        if (result.Error is not null || !result.Value)
        {
            return result;
        }

        if (DaoOptionsValidator.Validate(dao.Schema, options) is { } invalid)
        {
            return DataResults.Fail<bool>(invalid);
        }

        dao.Publish(EntityChange.Delete, entity, null);
        return DataResults.Ok(true);
    }
}

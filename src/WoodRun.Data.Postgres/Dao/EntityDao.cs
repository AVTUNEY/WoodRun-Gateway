using System.Text.Json.Nodes;
using WoodRun.Data.Postgres.Strategy;
using WoodRun.Schema;
using WoodRun.Schema.Errors;

namespace WoodRun.Data.Postgres.Dao;

public sealed class EntityDao : IEntityDao
{
    private readonly PostgresStrategy _strategy;
    private readonly DaoRegistry _registry;
    private readonly WriteChecks _checks;

    internal EntityDao(PostgresStrategy strategy, DaoRegistry registry)
    {
        _strategy = strategy;
        _registry = registry;
        _checks = new WriteChecks(strategy.Layout.Schema, registry);
    }

    public EntitySchema Schema => _strategy.Layout.Schema;

    public string Name => Schema.Name ?? "";

    public async Task<DataResult<JsonObject>> SelectAsync(JsonObject primaryKeyOrEntity, DaoOptions options, CancellationToken cancellationToken)
    {
        var primaryKey = Schema.ExtractPrimaryKeyValues(primaryKeyOrEntity);
        if (Schema.ValidatePrimaryKey(primaryKey).Errors is { } errors)
        {
            return DataResults.Fail<JsonObject>(DaoError.InvalidPrimaryKey((JsonObject)errors.ToJson()));
        }

        return await RowAsync(_strategy.SelectAsync(primaryKey, StrategyOptions(options), cancellationToken), options);
    }

    public async Task<DataResult<JsonObject>> SelectByFieldAsync(string field, JsonNode value, DaoOptions options, CancellationToken cancellationToken)
    {
        if (ValidateUnique(field, value, options) is { } invalid)
        {
            return DataResults.Fail<JsonObject>(invalid);
        }

        return await RowAsync(_strategy.SelectByFieldAsync(field, value, StrategyOptions(options), cancellationToken), options);
    }

    public Task<DataResult<JsonObject>> SelectByCacheKeyAsync(string cacheKey, DaoOptions options, CancellationToken cancellationToken) =>
        Schema.Definition.CacheKey is [var single]
            ? SelectByFieldAsync(single, cacheKey, options, cancellationToken)
            : RowAsync(_strategy.SelectByFieldAsync(TableLayout.CacheKeyColumn, cacheKey, StrategyOptions(options), cancellationToken), options);

    public async Task<DataResult<DaoPage>> PageAsync(int? size, string? offset, DaoOptions options, CancellationToken cancellationToken, string? foreignField = null, JsonObject? foreignKey = null)
    {
        var pageSize = size ?? options.PageSize;
        if (DaoOptionsValidator.Size(pageSize, options.MaxPageSize) is { } sizeError)
        {
            return DataResults.Fail<DaoPage>(DaoError.InvalidSize(sizeError));
        }

        if (DaoOptionsValidator.Validate(Schema, options) is { } invalid)
        {
            return DataResults.Fail<DaoPage>(invalid);
        }

        var request = new PageRequest { Size = pageSize, Offset = offset, ForeignField = foreignField, ForeignKey = foreignKey, Tags = options.Tags, TagsAny = options.TagsCondition == "or" };
        var page = await _strategy.PageAsync(request, StrategyOptions(options), cancellationToken);
        if (page.Error is { } error)
        {
            return DataResults.Fail<DaoPage>(error);
        }

        var entities = EntityRows.ToEntities(Schema, page.Value!.Rows, options, _registry.DefaultWorkspaceId);
        return entities.Error is { } rowError ? DataResults.Fail<DaoPage>(rowError) : DataResults.Ok(new DaoPage(entities.Value!, page.Value.Offset));
    }

    public async Task<DataResult<JsonObject>> InsertAsync(JsonObject entity, DaoOptions options, CancellationToken cancellationToken)
    {
        var checkedEntity = await _checks.InsertAsync(entity, options, cancellationToken);
        if (checkedEntity.Error is { } error)
        {
            return checkedEntity;
        }

        var row = await RowAsync(_strategy.InsertAsync(checkedEntity.Value!, StrategyOptions(options), cancellationToken), options);
        Publish(EntityChange.Create, row.Value, null);
        return row;
    }

    public Task<DataResult<JsonObject>> UpdateAsync(JsonObject primaryKey, JsonObject entity, DaoOptions options, CancellationToken cancellationToken) =>
        new EntityWrites(this, _strategy, _checks).UpdateAsync(primaryKey, entity, options, cancellationToken);

    public Task<DataResult<JsonObject>> UpdateByFieldAsync(string field, JsonNode value, JsonObject entity, DaoOptions options, CancellationToken cancellationToken) =>
        new EntityWrites(this, _strategy, _checks).UpdateByFieldAsync(field, value, entity, options, cancellationToken);

    public Task<DataResult<JsonObject>> UpsertAsync(JsonObject primaryKey, JsonObject entity, DaoOptions options, CancellationToken cancellationToken) =>
        new EntityWrites(this, _strategy, _checks).UpsertAsync(primaryKey, entity, options, cancellationToken);

    public Task<DataResult<JsonObject>> UpsertByFieldAsync(string field, JsonNode value, JsonObject entity, DaoOptions options, CancellationToken cancellationToken) =>
        new EntityWrites(this, _strategy, _checks).UpsertByFieldAsync(field, value, entity, options, cancellationToken);

    public Task<DataResult<bool>> DeleteAsync(JsonObject primaryKey, DaoOptions options, CancellationToken cancellationToken) =>
        new EntityWrites(this, _strategy, _checks).DeleteAsync(primaryKey, options, cancellationToken);

    public Task<DataResult<bool>> DeleteByFieldAsync(string field, JsonNode value, DaoOptions options, CancellationToken cancellationToken) =>
        new EntityWrites(this, _strategy, _checks).DeleteByFieldAsync(field, value, options, cancellationToken);

    public string CacheKey(JsonObject entity) => CacheKeys.For(Schema, entity, _registry.DefaultWorkspaceId);

    internal StrategyOptions StrategyOptions(DaoOptions options) => new()
    {
        WorkspaceId = options.AllWorkspaces ? null : options.WorkspaceId ?? _registry.DefaultWorkspaceId,
        Ttl = options.Ttl,
        SkipTtl = options.SkipTtl,
        Export = options.Export,
    };

    internal async Task<DataResult<JsonObject>> RowAsync(Task<DataResult<JsonObject>> pending, DaoOptions options)
    {
        var result = await pending;
        if (result.Error is not null || result.Value is null)
        {
            return result;
        }

        return EntityRows.ToEntity(Schema, result.Value, options, _registry.DefaultWorkspaceId);
    }

    internal DaoError? ValidateUnique(string field, JsonNode value, DaoOptions options)
    {
        var definition = Schema.FieldsByName[field];
        if (options.AllWorkspaces && !definition.UniqueAcrossWorkspaces)
        {
            return DaoError.InvalidUniqueGlobal(field);
        }

        if (Schema.ValidateField(definition, value) is { } error)
        {
            return definition.Type == WoodRun.Schema.Definitions.FieldType.Foreign
                ? DaoError.InvalidForeignKey(ErrorText.Tree(field, error))
                : DaoError.InvalidUnique(field, ErrorText.Of(error));
        }

        return DaoOptionsValidator.Validate(Schema, options);
    }

    internal void Publish(string operation, JsonObject? entity, JsonObject? old)
    {
        if (entity is not null)
        {
            _registry.OnChange?.Invoke(new EntityChange(operation, Name, entity, old));
        }
    }
}

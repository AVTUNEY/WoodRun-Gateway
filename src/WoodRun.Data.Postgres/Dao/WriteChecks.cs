using System.Text.Json.Nodes;
using WoodRun.Data.Postgres.Strategy;
using WoodRun.Schema;
using WoodRun.Schema.Errors;

namespace WoodRun.Data.Postgres.Dao;

internal sealed class WriteChecks(EntitySchema schema, DaoRegistry registry)
{
    private readonly ForeignResolver _resolver = new(registry);

    public async Task<DataResult<JsonObject>> InsertAsync(JsonObject entity, DaoOptions options, CancellationToken cancellationToken)
    {
        if (DaoOptionsValidator.Validate(schema, options) is { } invalid)
        {
            return DataResults.Fail<JsonObject>(invalid);
        }

        var processed = schema.ProcessAutoFields(entity, ProcessContext.Insert);
        if (processed.Errors is { } processErrors)
        {
            return DataResults.Fail<JsonObject>(DaoError.SchemaViolation(processErrors));
        }

        var toInsert = processed.Data!;
        if (await _resolver.ResolveAsync(schema, toInsert, cancellationToken) is { } unresolved)
        {
            return DataResults.Fail<JsonObject>(unresolved);
        }

        var validation = schema.ValidateInsert(toInsert, entity);
        return validation.Errors is { } errors
            ? DataResults.Fail<JsonObject>(DaoError.SchemaViolation(errors))
            : Finish(toInsert, entity, ProcessContext.Insert, options);
    }

    public async Task<(DataResult<JsonObject> Entity, JsonObject? Existing)> UpdateAsync(JsonObject entity, Func<DaoOptions, Task<DataResult<JsonObject>>> readExisting, DaoError notFound, DaoOptions options, CancellationToken cancellationToken)
    {
        if (DaoOptionsValidator.Validate(schema, options) is { } invalid)
        {
            return (DataResults.Fail<JsonObject>(invalid), null);
        }

        var processed = schema.ProcessAutoFields(entity, ProcessContext.Update);
        if (processed.Errors is { } processErrors)
        {
            return (DataResults.Fail<JsonObject>(DaoError.SchemaViolation(processErrors)), null);
        }

        var existing = await readExisting(options with { HideShorthands = true });
        if (existing.Error is { } readError)
        {
            return (DataResults.Fail<JsonObject>(readError), null);
        }

        if (existing.Value is not { } current)
        {
            return (DataResults.Fail<JsonObject>(notFound), null);
        }

        return (await MergeAndValidateAsync(processed, entity, current, options, cancellationToken), current);
    }

    public async Task<(DataResult<JsonObject> Entity, JsonObject? Existing)> UpsertAsync(JsonObject entity, Func<DaoOptions, Task<DataResult<JsonObject>>> readExisting, JsonObject uniqueKey, DaoOptions options, CancellationToken cancellationToken)
    {
        if (DaoOptionsValidator.Validate(schema, options) is { } invalid)
        {
            return (DataResults.Fail<JsonObject>(invalid), null);
        }

        var processed = schema.ProcessAutoFields(entity, ProcessContext.Upsert);
        if (processed.Errors is { } processErrors)
        {
            return (DataResults.Fail<JsonObject>(DaoError.SchemaViolation(processErrors)), null);
        }

        var existing = await readExisting(options);
        if (existing.Error is { } readError)
        {
            return (DataResults.Fail<JsonObject>(readError), null);
        }

        var toUpsert = processed.Data!;
        foreach (var (name, value) in uniqueKey)
        {
            toUpsert[name] = value?.DeepClone();
        }

        if (await _resolver.ResolveAsync(schema, toUpsert, cancellationToken) is { } unresolved)
        {
            return (DataResults.Fail<JsonObject>(unresolved), existing.Value);
        }

        var validation = schema.ValidateUpsert(toUpsert, entity);
        if (validation.Errors is { } errors)
        {
            return (DataResults.Fail<JsonObject>(DaoError.SchemaViolation(errors)), existing.Value);
        }

        return (Finish(toUpsert, entity, ProcessContext.Upsert, options), existing.Value);
    }

    private async Task<DataResult<JsonObject>> MergeAndValidateAsync(ProcessResult processed, JsonObject entity, JsonObject current, DaoOptions options, CancellationToken cancellationToken)
    {
        var toUpdate = processed.Data!;
        if (processed.CheckImmutableFields && schema.ValidateImmutableFields(toUpdate, current).Errors is { } immutable)
        {
            return DataResults.Fail<JsonObject>(DaoError.SchemaViolation(immutable));
        }

        toUpdate = schema.MergeValues(toUpdate, current);
        if (await _resolver.ResolveAsync(schema, toUpdate, cancellationToken) is { } unresolved)
        {
            return DataResults.Fail<JsonObject>(unresolved);
        }

        var validation = schema.ValidateUpdate(toUpdate, entity, current);
        return validation.Errors is { } errors
            ? DataResults.Fail<JsonObject>(DaoError.SchemaViolation(errors))
            : Finish(toUpdate, entity, ProcessContext.Update, options);
    }

    private DataResult<JsonObject> Finish(JsonObject data, JsonObject original, ProcessContext context, DaoOptions options)
    {
        if (options.Transform && schema.HasTransformations(data))
        {
            var transformed = schema.Transform(data, original, context);
            if (transformed.Error is { } error)
            {
                return DataResults.Fail<JsonObject>(DaoError.TransformationError(error));
            }

            data = transformed.Data!;
        }

        if (schema.Definition.CacheKey is { Count: > 1 })
        {
            data[TableLayout.CacheKeyColumn] = CacheKeys.For(schema, data, options.WorkspaceId ?? registry.DefaultWorkspaceId);
        }

        return DataResults.Ok(data);
    }
}

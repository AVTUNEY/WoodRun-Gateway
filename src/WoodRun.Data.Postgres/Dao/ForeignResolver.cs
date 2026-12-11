using System.Text.Json.Nodes;
using WoodRun.Data.Postgres.Strategy;
using WoodRun.Schema;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.Errors;

namespace WoodRun.Data.Postgres.Dao;

internal sealed class ForeignResolver(DaoRegistry registry)
{
    public async Task<DaoError?> ResolveAsync(EntitySchema schema, JsonObject entity, CancellationToken cancellationToken)
    {
        var errors = new JsonObject();
        var details = new List<string>();
        foreach (var field in schema.Fields.Where(static field => field.Type == FieldType.Foreign))
        {
            if (entity[field.Name] is not JsonObject value || schema.Registry.Get(field.Reference ?? "") is not { } foreign
                || foreign.ValidatePrimaryKey(value, ignoreOthers: true).IsValid)
            {
                continue;
            }

            var resolution = await ResolveOneAsync(foreign, value, cancellationToken);
            if (resolution.Error is { } error)
            {
                return error;
            }

            if (resolution.Value is { } primaryKey)
            {
                entity[field.Name] = primaryKey;
            }
            else if (resolution.Unresolved is { Count: > 0 } unresolved)
            {
                errors[field.Name] = unresolved;
                details.AddRange(unresolved.OrderBy(static entry => entry.Key, StringComparer.Ordinal)
                    .Select(entry => $"{field.Name}.{entry.Key}: {entry.Value!.GetValue<string>()}"));
            }
        }

        return errors.Count > 0 ? DaoError.ForeignKeysUnresolved(errors, details) : null;
    }

    private async Task<(JsonObject? Value, JsonObject? Unresolved, DaoError? Error)> ResolveOneAsync(EntitySchema foreign, JsonObject value, CancellationToken cancellationToken)
    {
        var unresolved = new JsonObject();
        foreach (var field in foreign.Fields.Where(field => field.Unique || foreign.Definition.EndpointKey == field.Name))
        {
            var unique = value[field.Name];
            if (unique is null || foreign.ValidateField(field, unique) is not null)
            {
                continue;
            }

            var found = await registry[foreign.Name!].SelectByFieldAsync(field.Name, unique, DaoOptions.Default, cancellationToken);
            if (found.Error is { } error)
            {
                return (null, null, error);
            }

            if (found.Value is { } entity)
            {
                return (foreign.ExtractPrimaryKeyValues(entity), null, null);
            }

            var described = new JsonObject { [field.Name] = unique.DeepClone() };
            unresolved[field.Name] = $"the foreign key cannot be resolved with '{LuaPrettyText.Write(described)}' for an existing '{foreign.Name}' entity";
        }

        return (null, unresolved, null);
    }
}

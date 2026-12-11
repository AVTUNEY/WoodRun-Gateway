using System.Text.Json.Nodes;
using WoodRun.Data.Postgres.Strategy;
using WoodRun.Schema;
using WoodRun.Schema.Errors;

namespace WoodRun.Data.Postgres.Dao;

internal static class EntityRows
{
    private const string WorkspaceField = "ws_id";

    public static DataResult<JsonObject> ToEntity(EntitySchema schema, JsonObject row, DaoOptions options, string defaultWorkspaceId)
    {
        var workspace = row[WorkspaceField]?.DeepClone();
        var data = row;
        if (options.Transform && schema.HasTransformations(row))
        {
            var transformed = schema.Transform(row, null, ProcessContext.Select);
            if (transformed.Error is { } error)
            {
                return DataResults.Fail<JsonObject>(DaoError.TransformationError(error));
            }

            data = transformed.Data!;
        }

        var processed = schema.ProcessAutoFields(data, ProcessContext.Select, new ProcessOptions
        {
            Nulls = options.Nulls,
            HideShorthands = options.HideShorthands,
            ShowWorkspaceId = options.ShowWorkspaceId,
        });
        if (processed.Errors is { } errors)
        {
            return DataResults.Fail<JsonObject>(DaoError.SchemaViolation(errors));
        }

        var entity = processed.Data!;
        if (options.ShowWorkspaceId && schema.Definition.Workspaceable)
        {
            entity[WorkspaceField] = workspace ?? JsonValue.Create(defaultWorkspaceId);
        }

        return DataResults.Ok(entity);
    }

    public static DataResult<List<JsonObject>> ToEntities(EntitySchema schema, IReadOnlyList<JsonObject> rows, DaoOptions options, string defaultWorkspaceId)
    {
        var entities = new List<JsonObject>(rows.Count);
        foreach (var row in rows)
        {
            var entity = ToEntity(schema, row, options, defaultWorkspaceId);
            if (entity.Error is { } error)
            {
                return DataResults.Fail<List<JsonObject>>(error);
            }

            entities.Add(entity.Value!);
        }

        return DataResults.Ok(entities);
    }
}

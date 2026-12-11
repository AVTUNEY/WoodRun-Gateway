using System.Text.Json.Nodes;
using WoodRun.Data.Postgres.Dao;
using WoodRun.Schema;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.Entities;
using WoodRun.Schema.Errors;

namespace WoodRun.Data.Postgres.Export;

public sealed class DatabaseExport(DaoRegistry daos, IReadOnlyList<string> entities)
{
    private const int PageSize = 1000;
    private const string IdField = "id";
    private const string EnabledField = "enabled";
    private const string ServicesEntity = "services";
    private const string RoutesEntity = "routes";
    private const string PluginsEntity = "plugins";
    private const string ServiceField = "service";

    private static readonly DaoOptions _options = new() { Nulls = true, AllWorkspaces = true, Export = true };

    public async Task<(JsonObject? Config, DaoError? Error)> ExportAsync(CancellationToken cancellationToken)
    {
        var (sorted, sortError) = SchemaTopologicalSort.Sort([.. entities.Where(daos.Contains).Select(name => daos[name].Schema)]);
        if (sorted is null)
        {
            return (null, DaoError.DatabaseError(sortError));
        }

        var config = new JsonObject { ["_format_version"] = "3.0", ["_transform"] = false };
        var disabled = new HashSet<string>(StringComparer.Ordinal);
        foreach (var schema in sorted.Where(static schema => schema.Definition.DbExport))
        {
            if (await ExportEntityAsync(config, schema, disabled, cancellationToken) is { } error)
            {
                return (null, error);
            }
        }

        return (config, null);
    }

    private async Task<DaoError?> ExportEntityAsync(JsonObject config, EntitySchema schema, HashSet<string> disabled, CancellationToken cancellationToken)
    {
        var foreignFields = schema.Fields.Where(static field => field.Type == FieldType.Foreign).Select(static field => field.Name).ToList();
        string? offset = null;
        do
        {
            var page = await daos.Generic(schema.Name!).PageAsync(PageSize, offset, _options, cancellationToken);
            if (page.Error is { } error)
            {
                return error;
            }

            foreach (var row in page.Value!.Entities)
            {
                if (Keep(schema.Name!, row, foreignFields, disabled))
                {
                    Rows(config, schema.Name!).Add((JsonNode?)row);
                }
            }

            offset = page.Value.Offset;
        }
        while (offset is not null);

        return null;
    }

    private static bool Keep(string entity, JsonObject row, IReadOnlyList<string> foreignFields, HashSet<string> disabled)
    {
        var id = Text(row[IdField]);
        if (entity == ServicesEntity && !Enabled(row))
        {
            disabled.Add(id);
            return false;
        }

        if (entity == RoutesEntity && Text((row[ServiceField] as JsonObject)?[IdField]) is { Length: > 0 } serviceId && disabled.Contains(serviceId))
        {
            disabled.Add(id);
            return false;
        }

        if (entity == PluginsEntity && !Enabled(row))
        {
            return false;
        }

        foreach (var field in foreignFields)
        {
            if (row[field] is JsonObject reference)
            {
                var foreignId = Text(reference[IdField]);
                if (disabled.Contains(foreignId))
                {
                    return false;
                }

                row[field] = foreignId;
            }
        }

        return true;
    }

    private static JsonArray Rows(JsonObject config, string entity)
    {
        if (config[entity] is not JsonArray rows)
        {
            rows = [];
            config[entity] = rows;
        }

        return rows;
    }

    private static bool Enabled(JsonObject row) => row[EnabledField] is not JsonValue value || !value.TryGetValue<bool>(out var enabled) || enabled;

    private static string Text(JsonNode? node) => node is JsonValue value && value.TryGetValue<string>(out var text) ? text : "";
}

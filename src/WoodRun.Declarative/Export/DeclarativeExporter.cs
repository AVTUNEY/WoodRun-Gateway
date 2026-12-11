using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Core.Snapshots;
using WoodRun.Declarative.Lua;
using WoodRun.Declarative.Parsing;
using WoodRun.Schema;
using WoodRun.Schema.Definitions;

namespace WoodRun.Declarative.Export;

public sealed class DeclarativeExporter(SchemaRegistry entities, IReadOnlyList<string> knownEntities)
{
    private const string WorkspacesEntity = "workspaces";
    private const string ServicesEntity = "services";
    private const string RoutesEntity = "routes";
    private const string PluginsEntity = "plugins";
    private const string EnabledField = "enabled";
    private const string IdField = "id";

    public JsonObject Export(ConfigSnapshot snapshot, ExportOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        options ??= ExportOptions.Table;
        var output = new JsonObject
        {
            ["_format_version"] = RoutePathMigration.CurrentFormatVersion,
            ["_transform"] = false,
        };
        var disabled = new HashSet<string>(StringComparer.Ordinal);
        foreach (var name in ExportedEntities(options))
        {
            var rows = ExportRows(name, snapshot.FindTable(name), options, disabled);
            if (rows.Count > 0)
            {
                output[name] = rows;
            }
        }

        return output;
    }

    public static string ToYaml(JsonObject exported) => YamlWriter.Write(exported);

    private IEnumerable<string> ExportedEntities(ExportOptions options) =>
        knownEntities.Where(name => !(options.SkipWorkspaces && name == WorkspacesEntity) && entities.Get(name)?.Definition.DbExport != false);

    private JsonArray ExportRows(string name, IEntityTable? table, ExportOptions options, HashSet<string> disabled)
    {
        var rows = new JsonArray();
        if (table is null)
        {
            return rows;
        }

        var foreignFields = entities.Get(name)!.Fields.Where(static field => field.Type == FieldType.Foreign).Select(static field => field.Name).ToList();
        foreach (var json in table.JsonRows.OrderBy(static row => row.GetProperty(IdField).GetString(), StringComparer.Ordinal))
        {
            var row = JsonNode.Parse(json.GetRawText())!.AsObject();
            if (options.SkipDisabledEntities && IsDisabled(name, row, disabled))
            {
                continue;
            }

            if (ReplaceForeignKeys(row, foreignFields, disabled))
            {
                rows.Add((JsonNode)row);
            }
        }

        return rows;
    }

    private static bool IsDisabled(string name, JsonObject row, HashSet<string> disabled)
    {
        var enabled = row[EnabledField]?.GetValueKind() != JsonValueKind.False;
        var id = LuaText.AsString(row[IdField]) ?? "";
        switch (name)
        {
            case ServicesEntity when !enabled:
                disabled.Add(id);
                return true;
            case RoutesEntity when row["service"] is JsonObject service && disabled.Contains(LuaText.AsString(service[IdField]) ?? ""):
                disabled.Add(id);
                return true;
            case PluginsEntity:
                return !enabled;
            default:
                return false;
        }
    }

    private static bool ReplaceForeignKeys(JsonObject row, IReadOnlyList<string> foreignFields, HashSet<string> disabled)
    {
        foreach (var field in foreignFields)
        {
            if (row[field] is JsonObject reference && LuaText.AsString(reference[IdField]) is { } id)
            {
                if (disabled.Contains(id))
                {
                    return false;
                }

                row[field] = id;
            }
        }

        return true;
    }
}

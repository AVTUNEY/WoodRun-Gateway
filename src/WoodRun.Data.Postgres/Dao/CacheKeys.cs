using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Schema;
using WoodRun.Schema.Definitions;

namespace WoodRun.Data.Postgres.Dao;

public static class CacheKeys
{
    private const int KeyParts = 5;
    private const string WorkspaceField = "ws_id";
    private const string KeysEntity = "keys";
    private const string KeyIdField = "kid";
    private const string KeySetField = "set";
    private const string Nil = "nil";

    public static string For(EntitySchema schema, JsonObject entity, string? workspaceId)
    {
        ArgumentNullException.ThrowIfNull(schema);
        ArgumentNullException.ThrowIfNull(entity);
        if (schema.Name == KeysEntity)
        {
            return ForKey(entity);
        }

        if (schema.Definition.Workspaceable && entity[WorkspaceField] is JsonValue ws && ws.GetValueKind() == JsonValueKind.String)
        {
            workspaceId = ws.GetValue<string>();
        }

        var values = Values(schema, entity, schema.Definition.CacheKey ?? []);
        if (values.All(static value => value is null))
        {
            values = Values(schema, entity, schema.PrimaryKey);
        }

        var parts = new List<string> { schema.Name ?? "" };
        parts.AddRange(values.Select(static value => value ?? ""));
        while (parts.Count < KeyParts + 1)
        {
            parts.Add("");
        }

        parts.Add(schema.Definition.Workspaceable ? workspaceId ?? "" : "");
        return string.Join(":", parts);
    }

    private static string ForKey(JsonObject key)
    {
        var kid = key[KeyIdField] is JsonValue value && value.TryGetValue<string>(out var text) ? text : Nil;
        var setId = (key[KeySetField] as JsonObject)?["id"] is JsonValue id && id.TryGetValue<string>(out var setText) ? setText : "";
        return string.Concat(KeysEntity, ":", kid, ":", setId);
    }

    private static List<string?> Values(EntitySchema schema, JsonObject entity, IReadOnlyList<string> names) =>
        [.. names.Select(name => Text(schema.FieldsByName.GetValueOrDefault(name), entity[name]))];

    private static string? Text(FieldDefinition? field, JsonNode? value)
    {
        if (field?.Type == FieldType.Foreign)
        {
            value = (value as JsonObject)?["id"];
        }

        return value switch
        {
            JsonValue text when text.GetValueKind() == JsonValueKind.String => text.GetValue<string>(),
            JsonValue number when number.GetValueKind() == JsonValueKind.Number => number.ToJsonString(),
            JsonValue flag when flag.GetValueKind() is JsonValueKind.True or JsonValueKind.False => flag.GetValue<bool>() ? "true" : "false",
            _ => null,
        };
    }
}

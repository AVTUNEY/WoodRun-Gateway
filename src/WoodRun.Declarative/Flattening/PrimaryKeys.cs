using System.Text.Json.Nodes;
using WoodRun.Declarative.Lua;
using WoodRun.Schema;
using WoodRun.Schema.Definitions;

namespace WoodRun.Declarative.Flattening;

internal static class PrimaryKeys
{
    private const string IdField = "id";
    private const string Separator = ":";

    public static string ToKeyString(EntitySchema schema, JsonObject item)
    {
        var primaryKey = schema.PrimaryKey;
        if (primaryKey.Count == 1)
        {
            return item.TryGetPropertyValue(primaryKey[0], out var value) ? LuaText.ToText(value) : "nil";
        }

        return string.Join(Separator, primaryKey.Select(name => CompositePart(schema, item, name)));
    }

    public static JsonObject Extract(EntitySchema schema, JsonObject entity)
    {
        var values = new JsonObject();
        foreach (var name in schema.PrimaryKey)
        {
            if (entity.TryGetPropertyValue(name, out var value))
            {
                values[name] = value?.DeepClone();
            }
        }

        return values;
    }

    public static string? SingleId(JsonObject? primaryKey) =>
        primaryKey is { Count: 1 } && primaryKey.TryGetPropertyValue(IdField, out var id) ? LuaText.AsString(id) : null;

    private static string CompositePart(EntitySchema schema, JsonObject item, string name)
    {
        if (!item.TryGetPropertyValue(name, out var value))
        {
            return "";
        }

        if (value is JsonObject foreign && schema.FieldsByName.GetValueOrDefault(name)?.Type == FieldType.Foreign)
        {
            return foreign.TryGetPropertyValue(IdField, out var id) ? LuaText.ToText(id) : "";
        }

        return LuaText.ToText(value);
    }
}

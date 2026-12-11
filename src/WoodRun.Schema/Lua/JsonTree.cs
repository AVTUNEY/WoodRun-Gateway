using System.Text.Json.Nodes;
using WoodRun.Schema.Definitions;

namespace WoodRun.Schema.Lua;

internal static class JsonTree
{
    public static FieldValue Get(JsonNode? table, string key) =>
        table is JsonObject entity && entity.TryGetPropertyValue(key, out var node) ? FieldValue.Of(node) : FieldValue.Absent;

    public static void Put(JsonObject table, string key, FieldValue value)
    {
        if (!value.IsPresent)
        {
            table.Remove(key);
            return;
        }

        if (table.TryGetPropertyValue(key, out var existing) && ReferenceEquals(existing, value.Node) && existing is not null)
        {
            return;
        }

        table[key] = Detached(value.Node);
    }

    public static JsonNode? Detached(JsonNode? node) => node?.Parent is null ? node : node.DeepClone();

    public static JsonObject CloneObject(JsonObject source) => source.DeepClone().AsObject();
}

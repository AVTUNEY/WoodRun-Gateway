using System.Text.Json.Nodes;

namespace WoodRun.Declarative.Lua;

internal static class LuaTables
{
    public static JsonNode? ForCjson(JsonNode? node) => node switch
    {
        JsonArray { Count: 0 } => new JsonObject(),
        JsonArray array => new JsonArray([.. array.Select(ForCjson)]),
        JsonObject table => new JsonObject(table.Select(static property => KeyValuePair.Create(property.Key, ForCjson(property.Value)))),
        _ => node?.DeepClone(),
    };
}

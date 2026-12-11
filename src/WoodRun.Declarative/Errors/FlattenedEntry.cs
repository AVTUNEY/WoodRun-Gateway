using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using WoodRun.Declarative.Lua;

namespace WoodRun.Declarative.Errors;

internal static partial class FlattenedEntry
{
    private const string NameField = "name";
    private const string IdField = "id";
    private const string TagsField = "tags";

    public static JsonObject Create(string entityType, JsonObject entity, JsonArray errors)
    {
        var entry = new JsonObject { ["errors"] = errors };
        if (LuaText.AsString(entity[NameField]) is { Length: > 0 } name)
        {
            entry["entity_name"] = name;
        }

        if (ValidTags(entity[TagsField]) is { } tags)
        {
            entry["entity_tags"] = LuaTables.ForCjson(tags);
        }

        if (ValidId(entity[IdField]) is { } id)
        {
            entry["entity_id"] = id;
        }

        entry["entity_type"] = Singular(entityType);
        entry["entity"] = LuaTables.ForCjson(entity);
        return entry;
    }

    public static string? ValidId(JsonNode? node) =>
        LuaText.AsString(node) is { } id && UuidPattern().IsMatch(id) ? id : null;

    private static JsonNode? ValidTags(JsonNode? node) => node switch
    {
        JsonArray array when array.All(static tag => LuaText.AsString(tag) is not null) => array,
        JsonObject { Count: 0 } table => table,
        _ => null,
    };

    private static string Singular(string noun) => noun.EndsWith('s') ? noun[..^1] : noun;

    [GeneratedRegex(@"\A[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}\z")]
    private static partial Regex UuidPattern();
}

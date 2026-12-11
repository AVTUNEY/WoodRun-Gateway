using System.Text.Json.Nodes;
using WoodRun.Schema.Definitions;

namespace WoodRun.Schema.Export;

internal static class ShorthandJson
{
    public static JsonArray Render(IEnumerable<ShorthandField> shorthands) =>
        [.. shorthands.Select(static shorthand => (JsonNode?)new JsonObject { [shorthand.Name] = FieldJson.Render(shorthand.Field) })];
}

using System.Text.Json.Nodes;

namespace WoodRun.Schema.Engine;

internal static class RecordValues
{
    public static JsonObject? AsRecord(JsonNode? value) => value switch
    {
        JsonObject record => record,
        JsonArray { Count: 0 } => [],
        _ => null,
    };
}

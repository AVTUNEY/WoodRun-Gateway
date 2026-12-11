using System.Text.Json;
using System.Text.Json.Nodes;

namespace WoodRun.Llm.Requests;

public static class LuaJson
{
    public static bool IsTruthy(JsonObject? table, string key)
    {
        if (table is null || !table.TryGetPropertyValue(key, out var value))
        {
            return false;
        }

        return value is not JsonValue scalar || scalar.GetValueKind() != JsonValueKind.False;
    }

    public static string? AsString(JsonNode? node) =>
        node is JsonValue scalar && scalar.GetValueKind() == JsonValueKind.String ? scalar.GetValue<string>() : null;

    public static bool IsNonEmptyArray(JsonNode? node) => node is JsonArray { Count: > 0 };

    public static double? AsNumber(JsonNode? node) =>
        node is JsonValue scalar && scalar.GetValueKind() == JsonValueKind.Number ? scalar.GetValue<double>() : null;

    public static JsonNode? Path(JsonNode? node, string first, string second) =>
        node is JsonObject outer && outer[first] is JsonObject inner ? inner[second] : null;
}

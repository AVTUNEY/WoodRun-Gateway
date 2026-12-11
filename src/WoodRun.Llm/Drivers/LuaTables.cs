using System.Text.Json;
using System.Text.Json.Nodes;

namespace WoodRun.Llm.Drivers;

internal static class LuaTables
{
    public static JsonNode? Get(JsonNode? node, string key) => node is JsonObject table ? table[key] : null;

    public static bool Has(JsonNode? node, string key) => node is JsonObject table && table.ContainsKey(key);

    public static bool IsTruthy(JsonNode? node, string key) =>
        Has(node, key) && (Get(node, key) is not JsonValue scalar || scalar.GetValueKind() != JsonValueKind.False);

    public static bool IsTable(JsonNode? node) => node is JsonObject or JsonArray;

    public static bool IsNonEmptyTable(JsonNode? node) => node is JsonObject { Count: > 0 } or JsonArray { Count: > 0 };

    public static void Copy(JsonObject target, string targetKey, JsonNode? source, string sourceKey)
    {
        if (Has(source, sourceKey))
        {
            target[targetKey] = Get(source, sourceKey)?.DeepClone();
        }
    }

    public static void CopyTruthy(JsonObject target, string targetKey, JsonNode? source, string sourceKey)
    {
        if (IsTruthy(source, sourceKey))
        {
            target[targetKey] = Get(source, sourceKey)?.DeepClone();
        }
    }

    public static LlmResult<JsonNode?> Decode(JsonNode? text)
    {
        if (text is not JsonValue scalar || scalar.GetValueKind() is not (JsonValueKind.String or JsonValueKind.Number))
        {
            return LlmResults.Fail<JsonNode?>("Expected value but found invalid token");
        }

        var raw = scalar.GetValueKind() == JsonValueKind.String ? scalar.GetValue<string>() : scalar.ToJsonString();
        return Decode(raw);
    }

    public static LlmResult<JsonNode?> Decode(string text)
    {
        try
        {
            return LlmResults.Ok(JsonNode.Parse(text));
        }
        catch (JsonException exception)
        {
            return LlmResults.Fail<JsonNode?>(exception.Message);
        }
    }

    public static JsonArray Sparse(SortedDictionary<int, JsonNode?> items)
    {
        var array = new JsonArray();
        foreach (var (index, item) in items)
        {
            while (array.Count < index)
            {
                array.Add((JsonNode?)null);
            }

            array.Add(item);
        }

        return array;
    }
}

using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Core.Lua;
using WoodRun.Llm.Requests;

namespace WoodRun.Llm.Drivers;

internal static class LlmLuaFields
{
    public static void Copy(JsonObject target, string key, JsonObject? source, string sourceKey)
    {
        if (source is not null && source.TryGetPropertyValue(sourceKey, out var value))
        {
            target[key] = value?.DeepClone();
            return;
        }

        target.Remove(key);
    }

    public static void CopyOr(JsonObject target, string key, JsonObject? source, string sourceKey, JsonNode fallback)
    {
        if (LuaJson.IsTruthy(source, sourceKey))
        {
            target[key] = source![sourceKey]?.DeepClone();
            return;
        }

        target[key] = fallback;
    }

    public static bool TryIterate(JsonNode? node, out IEnumerable<JsonNode?> items)
    {
        switch (node)
        {
            case JsonArray array:
                items = array;
                return true;
            case JsonObject:
                items = [];
                return true;
            default:
                items = [];
                return false;
        }
    }

    public static JsonObject? Decode(string? text)
    {
        if (text is null)
        {
            return null;
        }

        try
        {
            return JsonNode.Parse(text) as JsonObject ?? [];
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static string? Sum(JsonObject target, string key, JsonObject? source, string first, string second)
    {
        var left = Number(source, first);
        var right = Number(source, second);
        if (left is { } a && right is { } b)
        {
            target[key] = a + b;
            return null;
        }

        var failing = left is null ? first : second;
        return string.Concat("attempt to perform arithmetic on field '", failing, "' (a ", TypeName(source, failing), " value)");
    }

    public static string? Text(JsonNode? node) => node switch
    {
        JsonValue value when value.GetValueKind() == JsonValueKind.String => value.GetValue<string>(),
        JsonValue value when value.GetValueKind() == JsonValueKind.Number => LuaNumberText.Format(value.GetValue<double>()),
        _ => null,
    };

    private static double? Number(JsonObject? source, string key) => LuaJson.AsNumber(source?[key]);

    private static string TypeName(JsonObject? source, string key)
    {
        if (source is null || !source.TryGetPropertyValue(key, out var node))
        {
            return "nil";
        }

        return node switch
        {
            null => "userdata",
            JsonObject or JsonArray => "table",
            JsonValue value when value.GetValueKind() == JsonValueKind.String => "string",
            _ => "boolean",
        };
    }
}

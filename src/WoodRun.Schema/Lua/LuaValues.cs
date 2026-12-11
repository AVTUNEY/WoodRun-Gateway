using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Schema.Definitions;

namespace WoodRun.Schema.Lua;

internal static class LuaValues
{
    public static bool TryGetNumber(JsonNode? node, out double number)
    {
        number = 0;
        if (node is not JsonValue value || value.GetValueKind() != JsonValueKind.Number)
        {
            return false;
        }

        if (value.TryGetValue(out number))
        {
            return true;
        }

        number = double.Parse(value.ToJsonString(), CultureInfo.InvariantCulture);
        return true;
    }

    public static bool TryGetString(JsonNode? node, out string text)
    {
        text = "";
        if (node is not JsonValue value || value.GetValueKind() != JsonValueKind.String)
        {
            return false;
        }

        text = value.GetValue<string>();
        return true;
    }

    public static bool IsString(JsonNode? node) => node is JsonValue value && value.GetValueKind() == JsonValueKind.String;

    public static bool IsNumber(JsonNode? node) => node is JsonValue value && value.GetValueKind() == JsonValueKind.Number;

    public static bool IsBoolean(JsonNode? node) =>
        node is JsonValue value && value.GetValueKind() is JsonValueKind.True or JsonValueKind.False;

    public static bool IsTrue(JsonNode? node) => node is JsonValue value && value.GetValueKind() == JsonValueKind.True;

    public static bool IsTable(JsonNode? node) => node is JsonObject or JsonArray;

    public static bool IsSequence(JsonNode? node) => node switch
    {
        JsonArray => true,
        JsonObject table => table.Count == 0,
        _ => false,
    };

    public static bool IsEmptyTable(JsonNode? node) => node switch
    {
        JsonArray array => array.Count == 0,
        JsonObject table => table.Count == 0,
        _ => false,
    };

    public static bool IsNonEmpty(FieldValue value)
    {
        var node = value.Node;
        if (node is null || IsEmptyTable(node))
        {
            return false;
        }

        return !TryGetString(node, out var text) || text.Length > 0;
    }

    public static int Length(JsonNode? node) => node switch
    {
        JsonArray array => array.Count,
        JsonObject => 0,
        _ when TryGetString(node, out var text) => Encoding.UTF8.GetByteCount(text),
        _ => 0,
    };

    public static int CountPairs(JsonNode? node) => node switch
    {
        JsonArray array => array.Count,
        JsonObject table => table.Count,
        _ => 0,
    };

    public static IEnumerable<KeyValuePair<JsonNode, JsonNode?>> Pairs(JsonNode? node) => node switch
    {
        JsonArray array => array.Select(static (element, index) =>
            new KeyValuePair<JsonNode, JsonNode?>(JsonValue.Create((double)(index + 1)), element)),
        JsonObject table => table.Select(static property =>
            new KeyValuePair<JsonNode, JsonNode?>(JsonValue.Create(property.Key), property.Value)),
        _ => [],
    };

    public static bool RawEquals(JsonNode? left, JsonNode? right)
    {
        if (left is null || right is null)
        {
            return left is null && right is null;
        }

        if (IsTable(left) || IsTable(right))
        {
            return ReferenceEquals(left, right);
        }

        return ScalarEquals(left, right);
    }

    public static bool DeepEquals(JsonNode? left, JsonNode? right)
    {
        if (left is null || right is null)
        {
            return left is null && right is null;
        }

        if (!IsTable(left) || !IsTable(right))
        {
            return !IsTable(left) && !IsTable(right) && ScalarEquals(left, right);
        }

        var leftPairs = Pairs(left).ToDictionary(static pair => KeyText(pair.Key), static pair => pair.Value);
        var rightPairs = Pairs(right).ToDictionary(static pair => KeyText(pair.Key), static pair => pair.Value);
        return leftPairs.Count == rightPairs.Count
            && leftPairs.All(pair => rightPairs.TryGetValue(pair.Key, out var other) && DeepEquals(pair.Value, other));
    }

    public static string KeyText(JsonNode key) => (IsNumber(key) ? "#" : "") + LuaFormat.NodeText(key);

    private static bool ScalarEquals(JsonNode left, JsonNode right)
    {
        if (TryGetNumber(left, out var leftNumber))
        {
            return TryGetNumber(right, out var rightNumber) && leftNumber == rightNumber;
        }

        if (TryGetString(left, out var leftText))
        {
            return TryGetString(right, out var rightText) && string.Equals(leftText, rightText, StringComparison.Ordinal);
        }

        return IsBoolean(left) && IsBoolean(right) && IsTrue(left) == IsTrue(right);
    }
}

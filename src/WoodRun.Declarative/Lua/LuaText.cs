using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Core.Lua;

namespace WoodRun.Declarative.Lua;

internal static class LuaText
{
    public const string NullText = "userdata: NULL";

    private const string TableText = "table";

    public static string Number(double value) => LuaNumberText.Format(value);

    public static string ToText(JsonNode? node) => node switch
    {
        null => NullText,
        JsonObject or JsonArray => TableText,
        JsonValue value => ValueText(value),
        _ => NullText,
    };

    public static string? AsString(JsonNode? node) =>
        node is JsonValue value && value.GetValueKind() == JsonValueKind.String ? value.GetValue<string>() : null;

    public static bool IsTruthy(JsonObject table, string key) =>
        table.TryGetPropertyValue(key, out var node) && node?.GetValueKind() != JsonValueKind.False;

    private static string ValueText(JsonValue value) => value.GetValueKind() switch
    {
        JsonValueKind.String => value.GetValue<string>(),
        JsonValueKind.Number => Number(value.GetValue<double>()),
        JsonValueKind.True => "true",
        JsonValueKind.False => "false",
        _ => NullText,
    };
}

using System.Text.Json;
using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Traffic.Acme;

internal static class AcmeJson
{
    public static JsonNode? TryParse(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return null;
        }

        try
        {
            return JsonNode.Parse(text);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static JsonNode? Field(JsonNode? node, string name) => node is JsonObject json ? json[name] : null;

    public static string? String(JsonNode? node) =>
        node is JsonValue value && value.GetValueKind() == JsonValueKind.String ? value.GetValue<string>() : null;

    public static bool IsFalsy(JsonNode? node) => node is null || node.GetValueKind() == JsonValueKind.False;

    public static string? Text(JsonNode? node, string name) => String(Field(node, name));

    public static string Encode(JsonNode node) => node.ToJsonString();
}

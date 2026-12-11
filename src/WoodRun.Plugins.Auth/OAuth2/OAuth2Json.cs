using System.Text.Json;
using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Auth.OAuth2;

internal static class OAuth2Json
{
    private const string IdField = "id";

    public static JsonElement Element(JsonObject entity) => JsonElement.Parse(entity.ToJsonString());

    public static string? Text(JsonElement entity, string name) =>
        entity.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    public static double? Number(JsonElement entity, string name) =>
        entity.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDouble() : null;

    public static bool Flag(JsonElement entity, string name) =>
        entity.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.True;

    public static string? ForeignId(JsonElement entity, string name) =>
        entity.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Object ? Text(value, IdField) : null;

    public static bool HasForeign(JsonElement entity, string name) =>
        entity.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Object;

    public static IReadOnlyList<string>? Strings(JsonElement entity, string name)
    {
        if (!entity.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        var items = new List<string>(value.GetArrayLength());
        foreach (var item in value.EnumerateArray())
        {
            if (item.ValueKind == JsonValueKind.String)
            {
                items.Add(item.GetString()!);
            }
        }

        return items;
    }
}

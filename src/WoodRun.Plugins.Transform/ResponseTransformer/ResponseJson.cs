using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Core.Lua;

namespace WoodRun.Plugins.Transform.ResponseTransformer;

internal static class ResponseJson
{
    public static string? Transform(ResponseTransformerConfig config, string body)
    {
        JsonNode? parsed;
        try
        {
            parsed = JsonNode.Parse(body);
        }
        catch (JsonException)
        {
            return null;
        }

        if (parsed is not JsonObject json)
        {
            return parsed is JsonArray ? CjsonText.Encode(parsed, escapeForwardSlash: false, emptyArrayAsObject: false) : null;
        }

        foreach (var (name, _) in ResponseHeaders.Pairs(config.Remove.Json))
        {
            json.Remove(name);
        }

        foreach (var (oldName, newName) in ResponseHeaders.Pairs(config.Rename.Json))
        {
            if (json.ContainsKey(oldName) && newName is not null)
            {
                var value = json[oldName]?.DeepClone();
                json.Remove(oldName);
                json[newName] = value;
            }
        }

        Typed(config.Replace, (name, value) => { if (IsTruthy(json, name)) { json[name] = value; } });
        Typed(config.Add, (name, value) => { if (!IsTruthy(json, name)) { json[name] = value; } });
        Typed(config.Append, (name, value) => json[name] = Append(json[name], value));
        return CjsonText.Encode(json, escapeForwardSlash: false, emptyArrayAsObject: false);
    }

    private static void Typed(ResponseTransformerFields fields, Action<string, JsonNode?> apply)
    {
        var index = 0;
        foreach (var (name, value) in ResponseHeaders.Pairs(fields.Json))
        {
            var type = index < fields.JsonTypes.Count ? fields.JsonTypes[index] : null;
            index++;
            if (value is not null && Cast(Escaped(value), type) is { } cast)
            {
                apply(name, cast);
            }
        }
    }

    private static string Escaped(string value) =>
        CjsonText.Encode(JsonValue.Create(value))[1..^1].Replace("\\\"", "\"", StringComparison.Ordinal).Replace("\\/", "/", StringComparison.Ordinal);

    private static JsonValue? Cast(string value, string? type) => type switch
    {
        "number" => double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) ? JsonValue.Create(number) : null,
        "boolean" => JsonValue.Create(value == "true"),
        _ => JsonValue.Create(value),
    };

    private static bool IsTruthy(JsonObject json, string name) =>
        json.TryGetPropertyValue(name, out var value) && value?.GetValueKind() != JsonValueKind.False;

    private static JsonArray Append(JsonNode? current, JsonNode? value) => current switch
    {
        JsonValue text when text.GetValueKind() == JsonValueKind.String => new JsonArray(text.DeepClone(), value?.DeepClone()),
        JsonArray array => Appended(array, value),
        _ => new JsonArray(value?.DeepClone()),
    };

    private static JsonArray Appended(JsonArray array, JsonNode? value)
    {
        var copy = array.DeepClone().AsArray();
        copy.Add(value?.DeepClone());
        return copy;
    }
}

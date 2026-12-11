using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Core.Lua;

namespace WoodRun.Plugins.Ai.Tests.Support;

internal static class AiCjson
{
    public static JsonNode? Decode(string text)
    {
        var decoded = CjsonText.DecodeByteStrings(Encoding.UTF8.GetBytes(text));
        Assert.Null(decoded.Error);
        return Utf8(decoded.Value);
    }

    private static JsonNode? Utf8(JsonNode? node)
    {
        switch (node)
        {
            case JsonObject table:
                var converted = new JsonObject();
                foreach (var (key, value) in table)
                {
                    converted[Text(key)] = Utf8(value);
                }

                return converted;
            case JsonArray array:
                return new JsonArray([.. array.Select(Utf8)]);
            case JsonValue scalar when scalar.GetValueKind() == JsonValueKind.String:
                return JsonValue.Create(Text(scalar.GetValue<string>()));
            default:
                return node?.DeepClone();
        }
    }

    private static string Text(string bytes) => Encoding.UTF8.GetString(Encoding.Latin1.GetBytes(bytes));
}

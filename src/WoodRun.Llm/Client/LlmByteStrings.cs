using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace WoodRun.Llm.Client;

internal static class LlmByteStrings
{
    public static JsonNode? ToUtf8(JsonNode? node) => node switch
    {
        JsonObject table => Table(table),
        JsonArray array => Array(array),
        JsonValue text when text.GetValueKind() == JsonValueKind.String => JsonValue.Create(Text(text.GetValue<string>())),
        _ => node?.DeepClone(),
    };

    private static JsonObject Table(JsonObject table)
    {
        var converted = new JsonObject();
        foreach (var (key, value) in table)
        {
            converted[Text(key)] = ToUtf8(value);
        }

        return converted;
    }

    private static JsonArray Array(JsonArray array)
    {
        var converted = new JsonArray();
        foreach (var item in array)
        {
            converted.Add(ToUtf8(item));
        }

        return converted;
    }

    private static string Text(string bytes) => Encoding.UTF8.GetString(Encoding.Latin1.GetBytes(bytes));
}

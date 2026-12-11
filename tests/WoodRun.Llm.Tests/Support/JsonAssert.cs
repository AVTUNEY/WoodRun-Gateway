using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace WoodRun.Llm.Tests.Support;

internal static class JsonAssert
{
    public static void Same(JsonNode? expected, JsonNode? actual) => Assert.Equal(Canonical(expected), Canonical(actual));

    public static void Same(string expected, string actual) => Same(JsonNode.Parse(expected), JsonNode.Parse(actual));

    public static string Canonical(JsonNode? node) => node switch
    {
        null => "null",
        JsonObject table => "{" + string.Join(',', table.OrderBy(static pair => pair.Key, StringComparer.Ordinal).Select(static pair => JsonValue.Create(pair.Key).ToJsonString() + ":" + Canonical(pair.Value))) + "}",
        JsonArray array => "[" + string.Join(',', array.Select(Canonical)) + "]",
        JsonValue number when number.GetValueKind() == JsonValueKind.Number => double.Parse(number.ToJsonString(), CultureInfo.InvariantCulture).ToString("R", CultureInfo.InvariantCulture),
        _ => node.ToJsonString(),
    };
}

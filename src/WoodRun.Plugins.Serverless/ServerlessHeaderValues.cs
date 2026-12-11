using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Core.Lua;

namespace WoodRun.Plugins.Serverless;

internal static class ServerlessHeaderValues
{
    private const string EmptyValueReplacement = " ";

    public static string[] Normalize(string name, JsonNode? value) => value switch
    {
        JsonObject => [],
        JsonArray array => FromArray(name, array),
        JsonValue scalar => [FromScalar(name, scalar)],
        _ => throw Invalid(name, "userdata"),
    };

    private static string[] FromArray(string name, JsonArray array)
    {
        var values = new string[array.Count];
        for (var index = 0; index < array.Count; index++)
        {
            if (array[index] is not JsonValue element || element.GetValueKind() != JsonValueKind.String)
            {
                throw new InvalidOperationException($"invalid header value in array \"{name}\": got {LuaTypeOf(array[index])}, expected string");
            }

            values[index] = NonEmpty(element.GetValue<string>());
        }

        return values;
    }

    private static string FromScalar(string name, JsonValue value) => value.GetValueKind() switch
    {
        JsonValueKind.String => NonEmpty(value.GetValue<string>()),
        JsonValueKind.Number => LuaNumberText.Format(value.GetValue<double>()),
        JsonValueKind.True => "true",
        JsonValueKind.False => "false",
        _ => throw Invalid(name, "userdata"),
    };

    private static string NonEmpty(string value) => value.Length == 0 ? EmptyValueReplacement : value;

    private static InvalidOperationException Invalid(string name, string type) =>
        new($"invalid header value for \"{name}\": got {type}, expected string, number, boolean or array of strings");

    private static string LuaTypeOf(JsonNode? node) => node switch
    {
        JsonObject or JsonArray => "table",
        JsonValue value => value.GetValueKind() switch
        {
            JsonValueKind.Number => "number",
            JsonValueKind.True or JsonValueKind.False => "boolean",
            _ => "userdata",
        },
        _ => "userdata",
    };
}

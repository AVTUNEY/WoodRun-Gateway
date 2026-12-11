using System.Globalization;
using WoodRun.Schema.Errors;

namespace WoodRun.Declarative.Tests.ErrorFlattening;

internal static class ErrorTreeJson
{
    public static ErrorTree Read(JsonNode? node)
    {
        var tree = new ErrorTree();
        switch (node)
        {
            case JsonArray array:
                for (var index = 0; index < array.Count; index++)
                {
                    tree.Set(index + 1, Value(array[index]));
                }

                break;
            case JsonObject table:
                foreach (var (key, value) in table)
                {
                    tree.Set(Key(key), Value(value));
                }

                break;
        }

        return tree;
    }

    private static ErrorKey Key(string key) =>
        int.TryParse(key, NumberStyles.None, CultureInfo.InvariantCulture, out var index) ? ErrorKey.At(index) : ErrorKey.Of(key);

    private static ErrorValue? Value(JsonNode? node) => node switch
    {
        null => null,
        JsonValue value => new ErrorMessage(value.GetValue<string>()),
        _ => Read(node),
    };
}

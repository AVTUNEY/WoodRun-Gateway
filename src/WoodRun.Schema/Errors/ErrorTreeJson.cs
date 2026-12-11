using System.Text.Json.Nodes;

namespace WoodRun.Schema.Errors;

internal static class ErrorTreeJson
{
    public static JsonNode Serialize(ErrorTree tree) =>
        IsArrayLike(tree) ? SerializeArray(tree) : SerializeObject(tree);

    private static JsonNode? SerializeValue(ErrorValue value) => value switch
    {
        ErrorMessage message => JsonValue.Create(message.Text),
        ErrorTree tree => Serialize(tree),
        _ => null,
    };

    private static bool IsArrayLike(ErrorTree tree) =>
        tree.Count > 0 && tree.Entries.All(static entry => entry.Key.IsIndex && entry.Key.Index >= 1);

    private static JsonArray SerializeArray(ErrorTree tree)
    {
        var highest = tree.Entries.Max(static entry => entry.Key.Index);
        var array = new JsonArray();
        for (var index = 1; index <= highest; index++)
        {
            var value = tree[index];
            array.Add(value is null ? null : SerializeValue(value));
        }

        return array;
    }

    private static JsonObject SerializeObject(ErrorTree tree)
    {
        var json = new JsonObject();
        foreach (var entry in tree.Entries)
        {
            json[entry.Key.ToString()] = SerializeValue(entry.Value);
        }

        return json;
    }
}

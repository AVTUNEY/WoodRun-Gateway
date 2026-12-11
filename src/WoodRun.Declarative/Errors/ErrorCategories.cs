using System.Globalization;
using System.Text.Json.Nodes;
using WoodRun.Schema.Errors;

namespace WoodRun.Declarative.Errors;

internal static class ErrorCategories
{
    private const string EntityType = "entity";
    private const string FieldType = "field";

    public static JsonArray Categorize(ErrorTree errors)
    {
        var flattened = new JsonArray();
        Categorize(errors, null, flattened);
        return flattened;
    }

    private static void Categorize(ErrorTree errors, JsonNode? path, JsonArray flattened)
    {
        foreach (var (key, value) in ErrorDrain.Drain(errors))
        {
            if (key.Name == ErrorTree.EntityKey)
            {
                AddEntityError(value, flattened);
                continue;
            }

            var field = Join(path, key);
            switch (value)
            {
                case ErrorMessage message:
                    flattened.Add((JsonNode)Item(FieldType, message.Text, field));
                    break;
                case ErrorTree nested:
                    Categorize(nested, field, flattened);
                    break;
            }
        }
    }

    private static void AddEntityError(ErrorValue value, JsonArray flattened)
    {
        switch (value)
        {
            case ErrorMessage message:
                flattened.Add((JsonNode)Item(EntityType, message.Text, null));
                break;
            case ErrorTree tree:
                for (var index = 1; index <= tree.SequenceLength(); index++)
                {
                    AddEntityError(tree[index]!, flattened);
                }

                break;
        }
    }

    private static JsonValue Join(JsonNode? path, ErrorKey key)
    {
        var name = key.IsIndex ? key.Index.ToString(CultureInfo.InvariantCulture) : key.Name!;
        if (path is JsonValue value && value.TryGetValue<string>(out var prefix) && prefix.Length > 0)
        {
            return JsonValue.Create(prefix + "." + name);
        }

        return key.IsIndex ? JsonValue.Create(key.Index) : JsonValue.Create(name);
    }

    private static JsonObject Item(string type, string message, JsonNode? field)
    {
        var item = new JsonObject { ["type"] = type, ["message"] = message };
        if (field is not null)
        {
            item["field"] = field.DeepClone();
        }

        return item;
    }
}

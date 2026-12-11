using System.Text.Json.Nodes;

namespace WoodRun.Pdk.Requests;

public static class LuaArgs
{
    public static JsonObject ToJson(QueryArgs args)
    {
        ArgumentNullException.ThrowIfNull(args);
        var result = new JsonObject();
        foreach (var argument in args.Arguments)
        {
            Add(result, argument.Name, argument.Value);
        }

        return result;
    }

    public static void Add(JsonObject target, string name, string? value)
    {
        ArgumentNullException.ThrowIfNull(target);
        JsonNode node = value is null ? JsonValue.Create(true) : JsonValue.Create(value);
        if (!target.TryGetPropertyValue(name, out var existing))
        {
            target[name] = node;
            return;
        }

        if (existing is JsonArray array)
        {
            array.Add(node);
            return;
        }

        target[name] = new JsonArray(existing!.DeepClone(), node);
    }
}

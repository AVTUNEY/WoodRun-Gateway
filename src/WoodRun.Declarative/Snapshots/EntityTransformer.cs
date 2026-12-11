using System.Text.Json.Nodes;
using WoodRun.Declarative.Loading;
using WoodRun.Schema;

namespace WoodRun.Declarative.Snapshots;

internal static class EntityTransformer
{
    private const string TransformField = "_transform";

    public static bool IsEnabled(DeclarativeConfiguration configuration) =>
        configuration.Meta[TransformField] is not JsonValue value || value.GetValueKind() != System.Text.Json.JsonValueKind.False;

    public static JsonObject Apply(EntitySchema schema, JsonObject item)
    {
        if (!schema.HasTransformations(item))
        {
            return item;
        }

        var copy = item.DeepClone().AsObject();
        RemoveNulls(copy);
        var result = schema.Transform(copy);
        if (!result.IsValid)
        {
            throw new InvalidOperationException($"failed to transform {schema.Name}: {result.Error}");
        }

        RestoreNulls(item, result.Data!);
        return result.Data!;
    }

    private static void RemoveNulls(JsonObject node)
    {
        foreach (var key in node.Where(static pair => pair.Value is null).Select(static pair => pair.Key).ToList())
        {
            node.Remove(key);
        }

        foreach (var child in node.Select(static pair => pair.Value).OfType<JsonObject>())
        {
            RemoveNulls(child);
        }
    }

    private static void RestoreNulls(JsonObject original, JsonObject transformed)
    {
        foreach (var (key, value) in original)
        {
            if (value is null && !transformed.ContainsKey(key))
            {
                transformed[key] = null;
            }
            else if (value is JsonObject child && transformed[key] is JsonObject transformedChild)
            {
                RestoreNulls(child, transformedChild);
            }
        }
    }
}

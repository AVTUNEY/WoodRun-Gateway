using System.Text.Json.Nodes;
using WoodRun.Schema.Definitions;

namespace WoodRun.Schema.Lua;

internal static class LuaCollections
{
    public static JsonNode MakeArray(JsonNode table) => table is JsonObject { Count: 0 } ? new JsonArray() : table;

    public static JsonNode MakeSet(JsonNode table)
    {
        if (table is not JsonArray array)
        {
            return MakeArray(table);
        }

        var unique = new JsonArray();
        foreach (var element in array)
        {
            if (!unique.Any(existing => SameSetMember(existing, element)))
            {
                unique.Add(element?.DeepClone());
            }
        }

        return unique;
    }

    public static JsonNode Merge(JsonNode? bottom, JsonNode top) => Combine(bottom, top, static (_, _) => true);

    public static JsonNode NullAwareMerge(JsonNode first, JsonNode? second) =>
        Combine(first, second, static (existing, incoming) => !existing.IsPresent || incoming is not null);

    private static JsonNode Combine(JsonNode? first, JsonNode? second, Func<FieldValue, JsonNode?, bool> overrides)
    {
        if (IsArrayLike(first) && IsArrayLike(second) && (first is JsonArray || second is JsonArray))
        {
            return CombineArrays(first as JsonArray ?? [], second as JsonArray ?? [], overrides);
        }

        var result = new JsonObject();
        AddProperties(result, first, static (_, _) => true);
        AddProperties(result, second, overrides);
        return result;
    }

    private static JsonArray CombineArrays(JsonArray first, JsonArray second, Func<FieldValue, JsonNode?, bool> overrides)
    {
        var result = new JsonArray([.. first.Select(static element => element?.DeepClone())]);
        for (var index = 0; index < second.Count; index++)
        {
            var existing = index < result.Count ? FieldValue.Of(result[index]) : FieldValue.Absent;
            if (!overrides(existing, second[index]))
            {
                continue;
            }

            if (index < result.Count)
            {
                result[index] = second[index]?.DeepClone();
            }
            else
            {
                result.Add(second[index]?.DeepClone());
            }
        }

        return result;
    }

    private static void AddProperties(JsonObject result, JsonNode? source, Func<FieldValue, JsonNode?, bool> overrides)
    {
        if (source is not JsonObject table)
        {
            return;
        }

        foreach (var (key, value) in table)
        {
            if (overrides(JsonTree.Get(result, key), value))
            {
                result[key] = value?.DeepClone();
            }
        }
    }

    private static bool IsArrayLike(JsonNode? table) => table is null or JsonArray or JsonObject { Count: 0 };

    private static bool SameSetMember(JsonNode? existing, JsonNode? candidate) =>
        !LuaValues.IsTable(candidate) && LuaValues.RawEquals(existing, candidate);
}

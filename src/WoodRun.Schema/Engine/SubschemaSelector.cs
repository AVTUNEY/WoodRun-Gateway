using System.Text.Json.Nodes;
using WoodRun.Schema.Lua;

namespace WoodRun.Schema.Engine;

internal static class SubschemaSelector
{
    public static EntitySchema? Select(EntitySchema schema, JsonObject input)
    {
        if (schema.SubschemaKey is null || schema.Subschemas.Count == 0)
        {
            return null;
        }

        var key = JsonTree.Get(input, schema.SubschemaKey).Node;
        if (LuaValues.TryGetString(key, out var name))
        {
            return schema.Subschemas.GetValueOrDefault(name);
        }

        if (key is not JsonArray names)
        {
            return null;
        }

        foreach (var element in names)
        {
            if (LuaValues.TryGetString(element, out var candidate) && schema.Subschemas.TryGetValue(candidate, out var subschema))
            {
                return subschema;
            }
        }

        return null;
    }
}

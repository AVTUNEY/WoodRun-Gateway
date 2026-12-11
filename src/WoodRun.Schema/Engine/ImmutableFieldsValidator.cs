using System.Text.Json.Nodes;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.Errors;
using WoodRun.Schema.Lua;

namespace WoodRun.Schema.Engine;

internal static class ImmutableFieldsValidator
{
    public static ValidationResult Validate(EntitySchema schema, JsonObject input, JsonObject entity)
    {
        var errors = new ErrorTree();
        foreach (var field in schema.EachField(input))
        {
            var current = JsonTree.Get(entity, field.Name);
            if (!field.Immutable || !current.IsPresent)
            {
                continue;
            }

            var incoming = JsonTree.Get(input, field.Name);
            if (!IsUnchanged(incoming, current))
            {
                errors.Set(field.Name, ValidationMessages.Immutable);
            }
        }

        return ValidationResult.From(errors);
    }

    private static bool IsUnchanged(FieldValue incoming, FieldValue current)
    {
        if (!incoming.IsPresent)
        {
            return false;
        }

        return LuaValues.IsSequence(incoming.Node) && incoming.Node is not null
            ? SameElementsInAnyOrder(incoming.Node, current.Node)
            : LuaValues.DeepEquals(incoming.Node, current.Node);
    }

    private static bool SameElementsInAnyOrder(JsonNode incoming, JsonNode? current)
    {
        var left = incoming as JsonArray ?? [];
        var right = current as JsonArray ?? [];
        if (left.Count != LuaValues.Length(current))
        {
            return false;
        }

        var visited = new bool[right.Count];
        foreach (var element in left)
        {
            var match = Enumerable.Range(0, right.Count).FirstOrDefault(index => !visited[index] && LuaValues.RawEquals(element, right[index]), -1);
            if (match < 0)
            {
                return false;
            }

            visited[match] = true;
        }

        return true;
    }
}

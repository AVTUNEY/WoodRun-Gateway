using System.Text.Json.Nodes;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.Errors;
using WoodRun.Schema.Lua;

namespace WoodRun.Schema.Engine;

internal static class ShorthandExpander
{
    public static ErrorTree? Expand(EntitySchema schema, JsonObject data, bool isSelect, ProcessOptions options)
    {
        var errors = new ErrorTree();
        var validator = new FieldValidator(new ValidationRun(schema.Registry, isUpdate: false));
        foreach (var shorthand in schema.ShorthandFields)
        {
            var value = JsonTree.Get(data, shorthand.Name);
            if (value.IsPresent)
            {
                var error = validator.Validate(shorthand.Field, value.Node)
                    ?? AsError(DeprecationExclusiveness.Check(data, value, shorthand));
                if (error is null)
                {
                    Apply(data, shorthand, value);
                }

                errors.Set(shorthand.Name, error);
            }

            if (isSelect && !options.HideShorthands)
            {
                RestoreForOutput(data, shorthand);
            }
        }

        return errors.IsEmpty ? null : errors;
    }

    private static void Apply(JsonObject data, ShorthandField shorthand, FieldValue value)
    {
        data.Remove(shorthand.Name);
        var expanded = shorthand.Expand(value.Node);
        if (expanded is null)
        {
            return;
        }

        var deprecated = shorthand.Field.Deprecation is not null;
        foreach (var (key, newValue) in expanded.ToList())
        {
            var existing = JsonTree.Get(data, key);
            if (LuaValues.IsTable(newValue))
            {
                var source = existing.Node is null ? new JsonObject() : existing.Node;
                data[key] = deprecated
                    ? LuaCollections.NullAwareMerge(newValue!, source)
                    : LuaCollections.Merge(source, newValue!);
            }
            else if (!deprecated || existing.Node is null)
            {
                data[key] = newValue?.DeepClone();
            }
        }
    }

    private static void RestoreForOutput(JsonObject data, ShorthandField shorthand)
    {
        var replacement = shorthand.Field.Deprecation?.ReplacedWith is { Count: > 0 } replacements ? replacements[0] : null;
        if (replacement is not null)
        {
            var restored = replacement.ReverseMapping is null
                ? FieldPath.Walk(data, replacement.Path)
                : replacement.ReverseMapping(data);
            JsonTree.Put(data, shorthand.Name, restored);
        }
        else if (shorthand.TranslateBackwards is { } path)
        {
            JsonTree.Put(data, shorthand.Name, FieldPath.Walk(data, path));
        }
    }

    private static ErrorMessage? AsError(string? message) => message is null ? null : new ErrorMessage(message);
}

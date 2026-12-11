using System.Text.Json.Nodes;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.Lua;

namespace WoodRun.Schema.Engine;

internal static class SelectCleanup
{
    private const string TtlField = "ttl";
    private const string WorkspaceIdField = "ws_id";

    public static void Apply(EntitySchema schema, JsonObject data, ProcessOptions options)
    {
        if (schema.Definition.Ttl && JsonTree.Get(data, TtlField).IsNull && !options.Nulls)
        {
            data.Remove(TtlField);
        }

        foreach (var key in data.Select(static property => property.Key).ToList())
        {
            var field = schema.FieldsByName.GetValueOrDefault(key);
            if (field is not null)
            {
                BlankEmptyString(data, key, field, options);
            }
            else if (!IsKeptExtra(schema, key, options))
            {
                data.Remove(key);
            }
        }
    }

    private static void BlankEmptyString(JsonObject data, string key, FieldDefinition field, ProcessOptions options)
    {
        if (field.Type == FieldType.String && (field.LenMin ?? 1) > 0
            && LuaValues.TryGetString(data[key], out var text) && text.Length == 0)
        {
            JsonTree.Put(data, key, options.Nulls ? FieldValue.Null : FieldValue.Absent);
        }
    }

    private static bool IsKeptExtra(EntitySchema schema, string key, ProcessOptions options)
    {
        if ((key == TtlField && schema.Definition.Ttl) || (key == WorkspaceIdField && options.ShowWorkspaceId))
        {
            return true;
        }

        return schema.ShorthandFields.Any(shorthand => shorthand.Name == key
            && (shorthand.Field.Deprecation?.ReplacedWith is not null || shorthand.TranslateBackwards is not null));
    }
}

using System.Text.Json.Nodes;
using WoodRun.Schema;
using WoodRun.Schema.Definitions;

namespace WoodRun.Admin.Arguments;

internal static class ArgumentInference
{
    private const string TtlField = "ttl";

    public static LuaTable Infer(LuaTable arguments, EntitySchema? schema)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        if (schema is null)
        {
            return arguments;
        }

        foreach (var field in schema.EachField(ToJsonObject(arguments)))
        {
            if (arguments[field.Name] is { } value)
            {
                arguments[field.Name] = InferValue(value, field, schema.Registry);
            }
        }

        foreach (var shorthand in schema.Definition.ShorthandFields ?? [])
        {
            if (arguments[shorthand.Name] is { } value)
            {
                arguments[shorthand.Name] = InferValue(value, shorthand.Field, schema.Registry);
            }
        }

        if (schema.Definition.Ttl && arguments[TtlField] is string ttl && LuaNumber.Parse(ttl) is { } number)
        {
            arguments[TtlField] = number;
        }

        return arguments;
    }

    public static object InferValue(object value, FieldDefinition? field, SchemaRegistry? registry = null)
    {
        if (field is null)
        {
            return value;
        }

        if (value is string { Length: 0 } or LuaNull)
        {
            return LuaNull.Instance;
        }

        return field.Type switch
        {
            FieldType.Number or FieldType.Integer => value is string text && LuaNumber.Parse(text) is { } number ? number : value,
            FieldType.Boolean => value switch
            {
                "true" => true,
                "false" => false,
                _ => value,
            },
            FieldType.Array or FieldType.Set => InferElements(value, field.Elements, registry),
            FieldType.Foreign when value is LuaTable table => Infer(table, field.Reference is null ? null : registry?.Get(field.Reference)),
            FieldType.Map when value is LuaTable table => InferEach(table, static (_, _) => true, field.Values, registry),
            FieldType.Record when !field.Abstract && value is LuaTable table => InferRecord(table, field, registry),
            _ => value,
        };
    }

    private static LuaTable InferElements(object value, FieldDefinition? elements, SchemaRegistry? registry)
    {
        if (value is not LuaTable table)
        {
            table = new LuaTable();
            table.Append(value);
        }

        for (var index = 1; table[index] is { } item; index++)
        {
            table[index] = InferValue(item, elements, registry);
        }

        return table;
    }

    private static LuaTable InferRecord(LuaTable table, FieldDefinition record, SchemaRegistry? registry)
    {
        var fields = (record.Fields ?? []).Concat((record.ShorthandFields ?? []).Select(static shorthand => shorthand.Field)).ToList();
        foreach (var (key, value) in table.Entries.ToList())
        {
            if (key is string name && fields.FirstOrDefault(field => field.Name == name) is { } field)
            {
                table[key] = InferValue(value, field, registry);
            }
        }

        return table;
    }

    private static LuaTable InferEach(LuaTable table, Func<object, object, bool> filter, FieldDefinition? values, SchemaRegistry? registry)
    {
        foreach (var (key, value) in table.Entries.ToList().Where(entry => filter(entry.Key, entry.Value)))
        {
            table[key] = InferValue(value, values, registry);
        }

        return table;
    }

    private static JsonObject ToJsonObject(LuaTable arguments) => arguments.ToJson() as JsonObject ?? [];
}

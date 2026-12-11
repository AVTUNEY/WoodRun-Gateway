using WoodRun.Schema.Definitions;
using WoodRun.Schema.Lua;

namespace WoodRun.Schema.Entities;

public static class EntityFactory
{
    private const string NilableError = "%s: Entities cannot have nilable types.";
    private const string FunctionError = "%s: Entities cannot have function types.";
    private const string MapKeyError = "%s: Entities map keys must be strings.";
    private const string FunctionTypeName = "function";

    public static SchemaBuildResult Create(SchemaDefinition definition, SchemaRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(registry);
        foreach (var field in definition.Fields)
        {
            var error = FindFieldError(field);
            if (error is not null)
            {
                return SchemaBuildResult.Fail(LuaFormat.Format(error, field.Name));
            }
        }

        var entity = definition with { Fields = [.. definition.Fields.Select(RequireRecord)] };
        return EntitySchema.TryCreate(entity, registry);
    }

    public static string? NewSubschema(EntitySchema parent, string key, SchemaDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(parent);
        ArgumentNullException.ThrowIfNull(definition);
        return parent.NewSubschema(key, definition with { Fields = [.. definition.Fields.Select(RequireRecord)] });
    }

    internal static FieldDefinition MakeRecordsRequired(FieldDefinition field) => field with
    {
        Required = !field.IsRequiredSpecified || field.Required,
        Fields = field.Fields is null ? null : [.. field.Fields.Select(RequireRecord)],
    };

    private static FieldDefinition RequireRecord(FieldDefinition field) =>
        field.Type == FieldType.Record && !field.Abstract ? MakeRecordsRequired(field) : field;

    private static string? FindFieldError(FieldDefinition field)
    {
        if (field.Nilable)
        {
            return NilableError;
        }

        if (field.Abstract)
        {
            return null;
        }

        return field.Type switch
        {
            FieldType.Map when field.Keys?.Type != FieldType.String => MapKeyError,
            FieldType.Unknown when field.UnknownTypeName == FunctionTypeName => FunctionError,
            _ => null,
        };
    }
}

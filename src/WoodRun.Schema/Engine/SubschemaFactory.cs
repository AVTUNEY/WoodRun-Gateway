using WoodRun.Schema.Definitions;
using WoodRun.Schema.Errors;
using WoodRun.Schema.Lua;

namespace WoodRun.Schema.Engine;

internal static class SubschemaFactory
{
    private const string NilText = "nil";

    public static SchemaBuildResult Create(EntitySchema parent, string key, SchemaDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(definition);
        if (parent.SubschemaKey is null)
        {
            return SchemaBuildResult.Fail(LuaFormat.Format(ValidationMessages.SubschemaBadParent, key, parent.Name ?? NilText));
        }

        var built = EntitySchema.Build(definition, parent.Registry, isSubschema: true);
        if (built.Schema is null)
        {
            return built;
        }

        var error = CheckSpecializedFields(parent, key, built.Schema) ?? CheckAbstractFields(parent, key, built.Schema);
        return error is null ? built : SchemaBuildResult.Fail(error);
    }

    private static string? CheckSpecializedFields(EntitySchema parent, string key, EntitySchema subschema)
    {
        foreach (var field in subschema.Fields)
        {
            var parentField = parent.FieldsByName.GetValueOrDefault(field.Name);
            if (parentField is null)
            {
                return LuaFormat.Format(ValidationMessages.SubschemaBadField, key, field.Name);
            }

            if (!AreCompatible(parentField, field))
            {
                return LuaFormat.Format(ValidationMessages.SubschemaBadType, key, field.Name);
            }
        }

        return null;
    }

    private static string? CheckAbstractFields(EntitySchema parent, string key, EntitySchema subschema)
    {
        var missing = parent.Fields.FirstOrDefault(field =>
            field.Abstract && field.Required && !subschema.FieldsByName.ContainsKey(field.Name));
        return missing is null ? null : LuaFormat.Format(ValidationMessages.SubschemaUndefinedField, key, missing.Name);
    }

    private static bool AreCompatible(FieldDefinition parentField, FieldDefinition field)
    {
        if (parentField.Type == FieldType.Record && field.Type == FieldType.Json)
        {
            return true;
        }

        if (parentField.Type != field.Type)
        {
            return false;
        }

        return parentField.Type switch
        {
            FieldType.Array or FieldType.Set => parentField.Elements?.Type == field.Elements?.Type,
            FieldType.Map => parentField.Keys?.Type == field.Keys?.Type && parentField.Values?.Type == field.Values?.Type,
            _ => true,
        };
    }
}

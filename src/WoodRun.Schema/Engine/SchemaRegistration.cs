using WoodRun.Schema.Definitions;
using WoodRun.Schema.Errors;
using WoodRun.Schema.Lua;

namespace WoodRun.Schema.Engine;

internal static class SchemaRegistration
{
    public static string? Register(EntitySchema schema, bool isSubschema)
    {
        if (schema.Definition.Fields is null)
        {
            return ValidationMessages.SchemaNoFields;
        }

        foreach (var field in schema.Fields.Where(static field => field.Type == FieldType.Foreign))
        {
            var error = RegisterForeign(schema, field, isSubschema);
            if (error is not null)
            {
                return error;
            }
        }

        if (schema.Definition.Workspaceable && schema.Name is not null)
        {
            schema.Registry.AddWorkspaceable(schema);
        }

        if (schema.Name is not null)
        {
            schema.Registry.Register(schema);
        }

        return null;
    }

    private static string? RegisterForeign(EntitySchema schema, FieldDefinition field, bool isSubschema)
    {
        var reference = field.Reference ?? "";
        if (schema.Registry.Get(reference) is null)
        {
            return LuaFormat.Format(ValidationMessages.SchemaBadReference, field.Reference);
        }

        if (!isSubschema && schema.Name is not null)
        {
            schema.Registry.AddConstraint(reference, new SchemaConstraint(schema, field.Name, field.OnDelete));
        }

        return null;
    }
}

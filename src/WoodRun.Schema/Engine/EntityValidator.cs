using System.Text.Json.Nodes;
using WoodRun.Schema.Errors;
using WoodRun.Schema.Lua;

namespace WoodRun.Schema.Engine;

internal static class EntityValidator
{
    public static ValidationResult Validate(EntitySchema schema, JsonObject input, bool fullCheck, JsonObject? originalInput, JsonObject? readBeforeWriteEntity, ValidationRun run)
    {
        var subschemaError = CheckSubschemaKey(schema, input);
        if (subschemaError is not null)
        {
            return ValidationResult.From(subschemaError);
        }

        var errors = FieldsValidator.Validate(schema, input, run);
        foreach (var field in schema.EachField().Where(static field => field.Required))
        {
            var value = JsonTree.Get(input, field.Name);
            if (value.IsNull || (fullCheck && !value.IsPresent))
            {
                errors.Set(field.Name, ValidationMessages.Required);
            }
        }

        RunEntityChecks(schema, input, fullCheck, errors, run);
        TransformationChecks.Run(schema, input, originalInput, readBeforeWriteEntity, errors);
        return ValidationResult.From(errors);
    }

    private static void RunEntityChecks(EntitySchema schema, JsonObject input, bool fullCheck, ErrorTree errors, ValidationRun run)
    {
        EntityCheckRunner.RunAll(new SchemaScope(schema, null, run), schema.EntityChecks, input, fullCheck, errors);
        var subschema = schema.GetSubschema(input);
        if (subschema is not null)
        {
            EntityCheckRunner.RunAll(new SchemaScope(schema, subschema, run), subschema.EntityChecks, input, fullCheck, errors);
        }

        if (schema.Definition.Check is { } check && fullCheck)
        {
            SelfCheckRunner.Run(schema, check, input, errors, run);
        }
    }

    private static ErrorTree? CheckSubschemaKey(EntitySchema schema, JsonObject input)
    {
        if (schema.SubschemaKey is not { } key)
        {
            return null;
        }

        var value = JsonTree.Get(input, key).Node;
        if (value is null)
        {
            return Single(key, ValidationMessages.Required);
        }

        if (schema.GetSubschema(input) is not null)
        {
            return null;
        }

        var name = value is JsonArray names ? names.FirstOrDefault() : value;
        return Single(key, LuaFormat.Format(schema.Definition.SubschemaError ?? ValidationMessages.SubschemaUnknown, name));
    }

    private static ErrorTree Single(string key, string message)
    {
        var errors = new ErrorTree();
        errors.Set(key, message);
        return errors;
    }
}

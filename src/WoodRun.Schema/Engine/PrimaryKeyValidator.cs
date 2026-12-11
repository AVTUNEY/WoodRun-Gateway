using System.Text.Json.Nodes;
using WoodRun.Schema.Errors;
using WoodRun.Schema.Lua;

namespace WoodRun.Schema.Engine;

internal static class PrimaryKeyValidator
{
    public static ValidationResult Validate(EntitySchema schema, JsonObject primaryKey, bool ignoreOthers, ValidationRun run)
    {
        var errors = new ErrorTree();
        var validator = new FieldValidator(run);
        foreach (var name in schema.PrimaryKey)
        {
            var value = JsonTree.Get(primaryKey, name);
            var field = schema.FieldsByName.GetValueOrDefault(name);
            if (!value.IsPresent || IsFalse(value.Node))
            {
                errors.Set(name, ValidationMessages.MissingPrimaryKey);
            }
            else if (field is not null && (field.Required || field.Auto) && value.IsNull)
            {
                errors.Set(name, ValidationMessages.Required);
            }
            else if (field is not null)
            {
                errors.Set(name, validator.Validate(field, value.Node));
            }
        }

        if (!ignoreOthers)
        {
            foreach (var property in primaryKey.Where(property => !schema.PrimaryKey.Contains(property.Key)))
            {
                errors.Set(property.Key, ValidationMessages.NotPrimaryKey);
            }
        }

        return ValidationResult.From(errors);
    }

    private static bool IsFalse(JsonNode? node) => LuaValues.IsBoolean(node) && !LuaValues.IsTrue(node);
}

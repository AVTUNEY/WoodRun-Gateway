using System.Text.Json.Nodes;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.Errors;

namespace WoodRun.Schema.Engine;

internal static class FieldsValidator
{
    private const string TtlField = "ttl";
    private const string UpdatedAtField = "updated_at";

    public static ErrorTree Validate(EntitySchema schema, JsonObject input, ValidationRun run)
    {
        var errors = new ErrorTree();
        var subschema = schema.GetSubschema(input);
        var validator = new FieldValidator(run);
        foreach (var (key, value) in input)
        {
            var field = schema.FieldsByName.GetValueOrDefault(key);
            var specialized = subschema?.FieldsByName.GetValueOrDefault(key);
            if (field?.Type == FieldType.Json || specialized?.Type == FieldType.Json)
            {
                errors.Set(key, JsonFieldValidator.Validate(specialized ?? field!, key, input, run.Registry));
            }
            else if (!IsUnvalidated(schema, key))
            {
                errors.Set(key, ValidateKnownField(field, specialized, value, validator, run));
            }
        }

        return errors;
    }

    private static ErrorValue? ValidateKnownField(FieldDefinition? field, FieldDefinition? specialized, JsonNode? value, FieldValidator validator, ValidationRun run)
    {
        if (field is not null)
        {
            return validator.Validate(specialized ?? field, value);
        }

        if (value is null && run.Registry.Environment.IsDataPlane)
        {
            return null;
        }

        return new ErrorMessage(ValidationMessages.Unknown);
    }

    private static bool IsUnvalidated(EntitySchema schema, string key) =>
        key == UpdatedAtField || (key == TtlField && schema.Definition.Ttl);
}

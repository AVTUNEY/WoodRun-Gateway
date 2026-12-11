using System.Text.Json.Nodes;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.Errors;
using WoodRun.Schema.Lua;

namespace WoodRun.Schema.Engine;

internal static class JsonFieldValidator
{
    private const char NamespaceSeparator = '/';

    public static ErrorValue? Validate(FieldDefinition field, string fieldName, JsonObject input, SchemaRegistry registry)
    {
        var options = field.JsonSchema ?? new JsonSchemaOptions();
        if (options.Inline is not null)
        {
            return Run(options.Inline, input[fieldName]);
        }

        var parentKey = options.ParentSubschemaKey ?? "";
        if (!LuaValues.TryGetString(JsonTree.Get(input, parentKey).Node, out var subschemaName))
        {
            return options.Optional
                ? null
                : new ErrorMessage(LuaFormat.Format(ValidationMessages.JsonParentKeyMissing, fieldName, parentKey));
        }

        var schemaName = options.Namespace + NamespaceSeparator + subschemaName;
        var validator = registry.GetJsonSchema(schemaName) ?? options.Default;
        if (validator is not null)
        {
            return Run(validator, input[fieldName]);
        }

        return options.Optional
            ? null
            : new ErrorMessage(LuaFormat.Format(ValidationMessages.JsonSchemaNotFound, schemaName));
    }

    private static ErrorMessage? Run(JsonSchemaValidator validator, JsonNode? value)
    {
        var result = validator(value);
        return result.IsValid || result.Message is null ? null : new ErrorMessage(result.Message);
    }
}

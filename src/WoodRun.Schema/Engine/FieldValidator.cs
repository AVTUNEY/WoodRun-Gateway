using System.Text.Json.Nodes;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.Errors;
using WoodRun.Schema.Lua;

namespace WoodRun.Schema.Engine;

internal sealed class FieldValidator(ValidationRun run)
{
    private const string NullText = "null";
    private const string NilText = "nil";

    private static readonly FieldDefinition _untyped = new();

    public ErrorValue? Validate(FieldDefinition field, JsonNode? value, bool forceRequired = false)
    {
        if (value is null)
        {
            return ValidateNull(field, forceRequired);
        }

        if (field.Eq is { IsNull: true })
        {
            return new ErrorMessage(field.Err ?? LuaFormat.Format(ValidationMessages.Eq, NullText));
        }

        if (field.Abstract)
        {
            return new ErrorMessage(ValidationMessages.SubschemaAbstractField);
        }

        var typeCheck = CheckType(field, value);
        if (typeCheck.Error is not null || typeCheck.SkipValidators)
        {
            return typeCheck.Error;
        }

        var message = ValidatorPipeline.Run(field, value);
        return message is null ? null : new ErrorMessage(message);
    }

    private static ErrorMessage? ValidateNull(FieldDefinition field, bool forceRequired)
    {
        if (field.Ne is { IsNull: true })
        {
            return new ErrorMessage(field.Err ?? LuaFormat.Format(ValidationMessages.Ne, NullText));
        }

        if (field.Eq is { IsNull: false } eq)
        {
            return new ErrorMessage(LuaFormat.Format(ValidationMessages.Eq, LuaFormat.NodeText(eq.Node)));
        }

        return field.Required || forceRequired ? new ErrorMessage(ValidationMessages.Required) : null;
    }

    private TypeCheck CheckType(FieldDefinition field, JsonNode value) => field.Type switch
    {
        FieldType.Array => TypeCheck.From(ValidateSequence(field, value, ValidationMessages.Array)),
        FieldType.Set => TypeCheck.From(ValidateSequence(field, value, ValidationMessages.Set)),
        FieldType.Map => TypeCheck.From(ValidateMap(field, value)),
        FieldType.Record => TypeCheck.From(ValidateRecord(field, value)),
        FieldType.Foreign => TypeCheck.From(ValidateForeign(field, value)),
        FieldType.Integer => IsInteger(value) ? TypeCheck.Passed : TypeCheck.Failed(ValidationMessages.Integer),
        FieldType.String => CheckString(field, value),
        FieldType.Number => LuaValues.IsNumber(value) ? TypeCheck.Passed : TypeCheck.Failed(ValidationMessages.Number),
        FieldType.Boolean => LuaValues.IsBoolean(value) ? TypeCheck.Passed : TypeCheck.Failed(ValidationMessages.Boolean),
        FieldType.Json => TypeCheck.Accepted,
        FieldType.Any => TypeCheck.Passed,
        _ => TypeCheck.Failed(LuaFormat.Format(ValidationMessages.SchemaType, field.UnknownTypeName ?? NilText)),
    };

    private static bool IsInteger(JsonNode value) =>
        LuaValues.TryGetNumber(value, out var number) && double.IsFinite(number) && number == Math.Floor(number);

    private static TypeCheck CheckString(FieldDefinition field, JsonNode value)
    {
        if (!LuaValues.TryGetString(value, out var text))
        {
            return TypeCheck.Failed(ValidationMessages.String);
        }

        return field.Referenceable && VaultReferences.IsReference(text) ? TypeCheck.Accepted : TypeCheck.Passed;
    }

    private ErrorValue? ValidateSequence(FieldDefinition field, JsonNode value, string typeMessage)
    {
        if (!LuaValues.IsSequence(value))
        {
            return new ErrorMessage(typeMessage);
        }

        var elements = field.Elements ?? _untyped;
        var errors = new ErrorTree();
        var index = 0;
        foreach (var element in value as JsonArray ?? [])
        {
            index++;
            errors.Set(index, Validate(elements, element, forceRequired: true));
        }

        return errors.IsEmpty ? null : errors;
    }

    private ErrorValue? ValidateMap(FieldDefinition field, JsonNode value)
    {
        if (!LuaValues.IsTable(value))
        {
            return new ErrorMessage(ValidationMessages.Map);
        }

        foreach (var pair in LuaValues.Pairs(value))
        {
            var error = Validate(field.Keys ?? _untyped, pair.Key, forceRequired: true)
                ?? Validate(field.Values ?? _untyped, pair.Value, forceRequired: true);
            if (error is not null)
            {
                return error;
            }
        }

        return null;
    }

    private ErrorValue? ValidateRecord(FieldDefinition field, JsonNode value)
    {
        var record = RecordValues.AsRecord(value);
        if (record is null)
        {
            return new ErrorMessage(ValidationMessages.Record);
        }

        var schema = run.Registry.RecordSchema(field);
        var processed = schema.ProcessAutoFields(record, ProcessContext.Insert);
        if (processed.Data is null)
        {
            return processed.Errors;
        }

        return schema.Validate(processed.Data, fullCheck: true, null, null, run).Errors;
    }

    private ErrorTree? ValidateForeign(FieldDefinition field, JsonNode value)
    {
        var foreign = field.Reference is null ? null : run.Registry.Get(field.Reference);
        if (foreign is null)
        {
            return null;
        }

        var primaryKey = PrimaryKeyValidator.Validate(foreign, value as JsonObject ?? [], ignoreOthers: true, run);
        if (primaryKey.IsValid)
        {
            return null;
        }

        if (value is JsonObject entity && foreign.Validate(entity, fullCheck: false, null, null, run).Errors is { } errors)
        {
            return errors;
        }

        return primaryKey.Errors;
    }
}

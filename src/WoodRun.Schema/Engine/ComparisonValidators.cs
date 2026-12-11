using System.Text.Json.Nodes;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.Errors;
using WoodRun.Schema.Lua;

namespace WoodRun.Schema.Engine;

internal static class ComparisonValidators
{
    private const string NullText = "null";

    public static ValidatorOutcome Eq(JsonNode value, FieldDefinition field)
    {
        var wanted = field.Eq!;
        if (LuaValues.RawEquals(value, wanted.Node))
        {
            return ValidatorOutcome.Ok;
        }

        return ValidatorOutcome.Fail(LuaFormat.Format(ValidationMessages.Eq, wanted.IsNull ? NullText : LuaFormat.NodeText(wanted.Node)));
    }

    public static ValidatorOutcome Ne(JsonNode value, FieldDefinition field)
    {
        var wanted = field.Ne!;
        if (!LuaValues.RawEquals(value, wanted.Node))
        {
            return ValidatorOutcome.Ok;
        }

        return ValidatorOutcome.Fail(LuaFormat.Format(ValidationMessages.Ne, wanted.IsNull ? NullText : LuaFormat.NodeText(value)));
    }

    public static ValidatorOutcome OneOf(JsonNode value, FieldDefinition field)
    {
        var options = field.OneOf!;
        return ValidatorOutcome.When(
            options.Any(option => LuaValues.RawEquals(value, option.Node)),
            LuaFormat.Format(ValidationMessages.OneOf, OptionList(options)));
    }

    public static ValidatorOutcome NotOneOf(JsonNode value, FieldDefinition field)
    {
        var options = field.NotOneOf!;
        return ValidatorOutcome.When(
            !options.Any(option => LuaValues.RawEquals(value, option.Node)),
            LuaFormat.Format(ValidationMessages.NotOneOf, OptionList(options)));
    }

    public static ValidatorOutcome Gt(JsonNode value, FieldDefinition field)
    {
        var limit = field.Gt!.Value;
        return !LuaValues.TryGetNumber(value, out var number) || number > limit
            ? ValidatorOutcome.Ok
            : ValidatorOutcome.Fail(LuaFormat.Format(ValidationMessages.Gt, LuaFormat.Number(limit)));
    }

    public static ValidatorOutcome Timestamp(JsonNode value, FieldDefinition field) =>
        ValidatorOutcome.When(!LuaValues.TryGetNumber(value, out var number) || number > 0);

    public static ValidatorOutcome Between(JsonNode value, FieldDefinition field)
    {
        var limits = field.Between!;
        if (!LuaValues.TryGetNumber(value, out var number) || !(number < limits.Min || number > limits.Max))
        {
            return ValidatorOutcome.Ok;
        }

        return ValidatorOutcome.Fail(LuaFormat.Format(ValidationMessages.Between, limits.Min, limits.Max));
    }

    private static string OptionList(IEnumerable<Literal> options) =>
        string.Join(", ", options.Select(static option => LuaFormat.NodeText(option.Node)));
}

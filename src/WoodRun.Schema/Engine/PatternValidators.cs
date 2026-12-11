using System.Text.Json.Nodes;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.Errors;
using WoodRun.Schema.Lua;

namespace WoodRun.Schema.Engine;

internal static class PatternValidators
{
    public static ValidatorOutcome Match(JsonNode value, FieldDefinition field) =>
        !LuaValues.TryGetString(value, out var text) || field.Match!.IsFoundIn(text)
            ? ValidatorOutcome.Ok
            : ValidatorOutcome.Fail(LuaFormat.Format(ValidationMessages.Match, text));

    public static ValidatorOutcome NotMatch(JsonNode value, FieldDefinition field) =>
        !LuaValues.TryGetString(value, out var text) || !field.NotMatch!.IsFoundIn(text)
            ? ValidatorOutcome.Ok
            : ValidatorOutcome.Fail(LuaFormat.Format(ValidationMessages.NotMatch, text));

    public static ValidatorOutcome MatchAll(JsonNode value, FieldDefinition field)
    {
        if (!LuaValues.TryGetString(value, out var text))
        {
            return ValidatorOutcome.Ok;
        }

        var failed = field.MatchAll!.FirstOrDefault(rule => !rule.Pattern.IsFoundIn(text));
        return failed is null ? ValidatorOutcome.Ok : ValidatorOutcome.Fail(failed.Error);
    }

    public static ValidatorOutcome MatchNone(JsonNode value, FieldDefinition field)
    {
        if (!LuaValues.TryGetString(value, out var text))
        {
            return ValidatorOutcome.Ok;
        }

        var matched = field.MatchNone!.FirstOrDefault(rule => rule.Pattern.IsFoundIn(text));
        return matched is null ? ValidatorOutcome.Ok : ValidatorOutcome.Fail(matched.Error);
    }

    public static ValidatorOutcome MatchAny(JsonNode value, FieldDefinition field)
    {
        var rule = field.MatchAny!;
        return !LuaValues.TryGetString(value, out var text) || rule.Patterns.Any(pattern => pattern.IsFoundIn(text))
            ? ValidatorOutcome.Ok
            : ValidatorOutcome.Fail(rule.Error);
    }
}

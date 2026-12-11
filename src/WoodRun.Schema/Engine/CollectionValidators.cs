using System.Text.Json.Nodes;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.Errors;
using WoodRun.Schema.Lua;

namespace WoodRun.Schema.Engine;

internal static class CollectionValidators
{
    public static ValidatorOutcome Contains(JsonNode value, FieldDefinition field)
    {
        var wanted = field.Contains!;
        var elements = value as JsonArray ?? [];
        return ValidatorOutcome.When(
            elements.Any(element => LuaValues.RawEquals(element, wanted.Node)),
            LuaFormat.Format(ValidationMessages.Contains, LuaFormat.NodeText(wanted.Node)));
    }

    public static ValidatorOutcome Custom(JsonNode value, FieldDefinition field)
    {
        var result = field.CustomValidator!(value);
        return result.IsValid ? ValidatorOutcome.Ok : ValidatorOutcome.Fail(result.Message);
    }

    public static ValidatorOutcome MutuallyExclusiveSubsets(JsonNode value, FieldDefinition field)
    {
        var subsets = field.MutuallyExclusiveSubsets!;
        var memberOf = new List<IReadOnlyList<string>>();
        foreach (var element in value as JsonArray ?? [])
        {
            if (!LuaValues.TryGetString(element, out var text))
            {
                continue;
            }

            var subset = subsets.LastOrDefault(candidate => candidate.Contains(text, StringComparer.Ordinal));
            if (subset is not null && !memberOf.Contains(subset))
            {
                memberOf.Add(subset);
            }
        }

        return ValidatorOutcome.When(
            memberOf.Count <= 1,
            LuaFormat.Format(ValidationMessages.MutuallyExclusiveSets, LuaFormat.QuotedGroups(memberOf)));
    }
}

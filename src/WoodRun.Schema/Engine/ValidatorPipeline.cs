using System.Text.Json.Nodes;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.Errors;
using WoodRun.Schema.Lua;

namespace WoodRun.Schema.Engine;

internal static class ValidatorPipeline
{
    private static readonly ValueValidator[] _validators =
    [
        new("eq", static field => field.Eq is not null, ComparisonValidators.Eq, ValidationMessages.Eq),
        new("ne", static field => field.Ne is not null, ComparisonValidators.Ne, ValidationMessages.Ne),
        new("not_one_of", static field => field.NotOneOf is not null, ComparisonValidators.NotOneOf, ValidationMessages.NotOneOf),
        new("one_of", static field => field.OneOf is not null, ComparisonValidators.OneOf, ValidationMessages.OneOf),
        new("gt", static field => field.Gt is not null, ComparisonValidators.Gt, ValidationMessages.Gt),
        new("timestamp", static field => field.Timestamp, ComparisonValidators.Timestamp, ValidationMessages.Timestamp),
        new("uuid", static field => field.Uuid, TextValidators.Uuid, ValidationMessages.Uuid),
        new("is_regex", static field => field.IsRegex, TextValidators.IsRegex, ValidationMessages.IsRegex),
        new("between", static field => field.Between is not null, ComparisonValidators.Between, ValidationMessages.Between),
        new("len_eq", static field => field.LenEq is not null, TextValidators.LenEq, ValidationMessages.LenEq),
        new("len_min", static field => TextValidators.EffectiveLenMin(field) is not null, TextValidators.LenMin, ValidationMessages.LenMin),
        new("len_max", static field => field.LenMax is not null, TextValidators.LenMax, ValidationMessages.LenMax),
        new("starts_with", static field => field.StartsWith is not null, TextValidators.StartsWith, ValidationMessages.StartsWith),
        new("not_match", static field => field.NotMatch is not null, PatternValidators.NotMatch, ValidationMessages.NotMatch),
        new("match_none", static field => field.MatchNone is not null, PatternValidators.MatchNone, ValidationMessages.MatchNone),
        new("match", static field => field.Match is not null, PatternValidators.Match, ValidationMessages.Match),
        new("match_all", static field => field.MatchAll is not null, PatternValidators.MatchAll, ValidationMessages.MatchAll),
        new("match_any", static field => field.MatchAny is not null, PatternValidators.MatchAny, ValidationMessages.MatchAny),
        new("contains", static field => field.Contains is not null, CollectionValidators.Contains, ValidationMessages.Contains),
        new("custom_validator", static field => field.CustomValidator is not null, CollectionValidators.Custom, ValidationMessages.Validation),
        new("mutually_exclusive_subsets", static field => field.MutuallyExclusiveSubsets is not null, CollectionValidators.MutuallyExclusiveSubsets, ValidationMessages.Validation),
    ];

    public static IReadOnlyList<string> Names { get; } = [.. _validators.Select(static validator => validator.Name)];

    public static string? Run(FieldDefinition field, JsonNode value)
    {
        foreach (var validator in _validators)
        {
            if (!validator.IsDeclared(field))
            {
                continue;
            }

            var outcome = validator.Check(value, field);
            if (!outcome.IsValid)
            {
                return field.Err ?? outcome.Message ?? LuaFormat.Format(validator.DefaultTemplate, value);
            }
        }

        return null;
    }
}

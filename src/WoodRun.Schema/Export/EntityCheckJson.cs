using System.Text.Json.Nodes;
using WoodRun.Schema.EntityChecks;

namespace WoodRun.Schema.Export;

internal static class EntityCheckJson
{
    public static JsonObject Render(EntityCheck check) => new() { [check.CheckName] = Arguments(check) };

    private static JsonNode Arguments(EntityCheck check) => check switch
    {
        AtLeastOneOfCheck at => JsonValues.Strings(at.Fields),
        OnlyOneOfCheck only => JsonValues.Strings(only.Fields),
        MutuallyRequiredCheck required => JsonValues.Strings(required.Fields),
        MutuallyExclusiveCheck exclusive => JsonValues.Strings(exclusive.Fields),
        DistinctCheck distinct => JsonValues.Strings(distinct.Fields),
        MutuallyExclusiveSetsCheck sets => WithRunFlags(check, new JsonObject { ["set1"] = JsonValues.Strings(sets.Set1), ["set2"] = JsonValues.Strings(sets.Set2) }),
        ConditionalCheck conditional => WithRunFlags(check, Conditional(conditional)),
        ConditionalAtLeastOneOfCheck conditional => WithRunFlags(check, ConditionalAtLeastOneOf(conditional)),
        CustomEntityCheck custom => WithRunFlags(check, new JsonObject { ["field_sources"] = JsonValues.Strings(custom.FieldSources) }),
        _ => new JsonObject(),
    };

    private static JsonObject Conditional(ConditionalCheck check)
    {
        var json = new JsonObject
        {
            ["if_field"] = check.IfField,
            ["if_match"] = FieldJson.Render(check.IfMatch),
            ["then_field"] = check.ThenField,
            ["then_match"] = FieldJson.Render(check.ThenMatch),
        };
        if (check.ThenErr is { } error)
        {
            json["then_err"] = error;
        }

        return json;
    }

    private static JsonObject ConditionalAtLeastOneOf(ConditionalAtLeastOneOfCheck check)
    {
        var json = new JsonObject
        {
            ["if_field"] = check.IfField,
            ["if_match"] = FieldJson.Render(check.IfMatch),
            ["then_at_least_one_of"] = JsonValues.Strings(check.ThenAtLeastOneOf),
        };
        AddText(json, "then_err", check.ThenErr);
        if (check.ElseMatch is { } elseMatch)
        {
            json["else_match"] = FieldJson.Render(elseMatch);
        }

        if (check.ElseThenAtLeastOneOf is { } elseFields)
        {
            json["else_then_at_least_one_of"] = JsonValues.Strings(elseFields);
        }

        AddText(json, "else_then_err", check.ElseThenErr);
        return json;
    }

    private static JsonObject WithRunFlags(EntityCheck check, JsonObject json)
    {
        if (check.RunWithMissingFields)
        {
            json["run_with_missing_fields"] = true;
        }

        if (check.RunWithInvalidFields)
        {
            json["run_with_invalid_fields"] = true;
        }

        return json;
    }

    private static void AddText(JsonObject json, string key, string? value)
    {
        if (value is not null)
        {
            json[key] = value;
        }
    }
}

using System.Text.Json.Nodes;
using WoodRun.Schema.Definitions;

namespace WoodRun.Schema.Export;

internal static class FieldJson
{
    public static JsonObject Render(FieldDefinition field)
    {
        var json = new JsonObject();
        AddShape(json, field);
        AddFlags(json, field);
        AddConstraints(json, field);
        AddPatterns(json, field);
        AddNested(json, field);
        return json;
    }

    private static void AddShape(JsonObject json, FieldDefinition field)
    {
        if (field.Type != FieldType.Unset)
        {
            json["type"] = field.Type == FieldType.Unknown ? field.UnknownTypeName : field.Type.ToString().ToLowerInvariant();
        }

        if (field.IsRequiredSpecified)
        {
            json["required"] = field.Required;
        }

        Set(json, "default", field.Default is { } value ? JsonValues.Literal(value, field.Type == FieldType.Array) : null, field.Default is not null);
        Set(json, "description", field.Description);
        Set(json, "reference", field.Reference);
        Set(json, "on_delete", field.OnDelete);
        Set(json, "err", field.Err);
    }

    private static void AddFlags(JsonObject json, FieldDefinition field)
    {
        Flag(json, "nilable", field.Nilable);
        Flag(json, "abstract", field.Abstract);
        Flag(json, "auto", field.Auto);
        if (field.IsUniqueSpecified)
        {
            json["unique"] = field.Unique;
        }
        Flag(json, "immutable", field.Immutable);
        Flag(json, "referenceable", field.Referenceable);
        Flag(json, "encrypted", field.Encrypted);
        Flag(json, "transient", field.Transient);
        Flag(json, "unique_across_ws", field.UniqueAcrossWorkspaces);
        Flag(json, "timestamp", field.Timestamp);
        Flag(json, "uuid", field.Uuid);
        Flag(json, "is_regex", field.IsRegex);
    }

    private static void AddConstraints(JsonObject json, FieldDefinition field)
    {
        Set(json, "eq", field.Eq is { } eq ? JsonValues.Literal(eq, false) : null, field.Eq is not null);
        Set(json, "ne", field.Ne is { } ne ? JsonValues.Literal(ne, false) : null, field.Ne is not null);
        Set(json, "gt", field.Gt is { } gt ? JsonValues.Number(gt) : null);
        Set(json, "between", field.Between is { } range ? new JsonArray(JsonValues.Number(range.Min), JsonValues.Number(range.Max)) : null);
        Set(json, "len_eq", field.LenEq);
        Set(json, "len_min", field.LenMin);
        Set(json, "len_max", field.LenMax);
        Set(json, "one_of", field.OneOf is { } oneOf ? JsonValues.Literals(oneOf) : null);
        Set(json, "not_one_of", field.NotOneOf is { } notOneOf ? JsonValues.Literals(notOneOf) : null);
        Set(json, "contains", field.Contains is { } contains ? JsonValues.Literal(contains, false) : null);
        Set(json, "mutually_exclusive_subsets", field.MutuallyExclusiveSubsets is { } subsets
            ? new JsonArray([.. subsets.Select(static subset => (JsonNode?)JsonValues.Strings(subset))])
            : null);
    }

    private static void AddPatterns(JsonObject json, FieldDefinition field)
    {
        Set(json, "match", field.Match?.Source);
        Set(json, "not_match", field.NotMatch?.Source);
        Set(json, "starts_with", field.StartsWith);
        Set(json, "match_all", field.MatchAll is { } all ? Rules(all) : null);
        Set(json, "match_none", field.MatchNone is { } none ? Rules(none) : null);
        if (field.MatchAny is { } any)
        {
            var rule = new JsonObject { ["patterns"] = JsonValues.Strings(any.Patterns.Select(static pattern => pattern.Source)) };
            Set(rule, "err", any.Error);
            json["match_any"] = rule;
        }
    }

    private static void AddNested(JsonObject json, FieldDefinition field)
    {
        Set(json, "elements", field.Elements is { } elements ? Render(elements) : null);
        Set(json, "keys", field.Keys is { } keys ? Render(keys) : null);
        Set(json, "values", field.Values is { } values ? Render(values) : null);
        Set(json, "fields", field.Fields is { } fields ? SchemaJson.Fields(fields) : null);
        Set(json, "entity_checks", field.EntityChecks is { Count: > 0 } checks ? SchemaJson.Checks(checks) : null);
        Set(json, "shorthand_fields", field.ShorthandFields is { Count: > 0 } shorthands ? ShorthandJson.Render(shorthands) : null);
        Set(json, "deprecation", field.Deprecation is { } deprecation ? DeprecationJson.Render(deprecation) : null);
        Set(json, "json_schema", field.JsonSchema is { } schema ? JsonSchemaJson.Render(schema) : null);
    }

    private static JsonArray Rules(IEnumerable<PatternRule> rules) => [.. rules.Select(static rule =>
    {
        var json = new JsonObject { ["pattern"] = rule.Pattern.Source };
        Set(json, "err", rule.Error);
        return (JsonNode?)json;
    })];

    private static void Flag(JsonObject json, string key, bool value)
    {
        if (value)
        {
            json[key] = true;
        }
    }

    private static void Set(JsonObject json, string key, JsonNode? value, bool present = false)
    {
        if (value is not null || present)
        {
            json[key] = value;
        }
    }

    private static void Set(JsonObject json, string key, string? value) => Set(json, key, value is null ? null : JsonValue.Create(value));

    private static void Set(JsonObject json, string key, int? value) => Set(json, key, value is null ? null : JsonValue.Create(value.Value));
}

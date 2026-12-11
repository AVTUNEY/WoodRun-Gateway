using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using WoodRun.Schema;
using WoodRun.Schema.Errors;

namespace WoodRun.Data.Postgres.Dao;

internal static partial class DaoOptionsValidator
{
    private const int MaxTtl = 100000000;
    private const int MaxTags = 5;
    private const string TagsField = "tags";

    public static DaoError? Validate(EntitySchema schema, DaoOptions options)
    {
        var errors = new JsonObject();
        if (options.Ttl is { } ttl)
        {
            errors["ttl"] = !schema.Definition.Ttl ? $"cannot be used with '{schema.Name}'"
                : Math.Floor(ttl) != ttl || ttl < 0 || ttl > MaxTtl ? $"must be an integer between 0 and {MaxTtl}"
                : null;
        }

        if (options.Tags is { } tags)
        {
            ValidateTags(schema, tags, options.TagsCondition, errors);
        }

        foreach (var key in errors.Where(static entry => entry.Value is null).Select(static entry => entry.Key).ToList())
        {
            errors.Remove(key);
        }

        return errors.Count > 0 ? DaoError.InvalidOptions(errors) : null;
    }

    public static string? Size(int size, int maximum) =>
        size < 1 || size > maximum ? $"size must be an integer between 1 and {maximum}" : null;

    private static void ValidateTags(EntitySchema schema, IReadOnlyList<string> tags, string? condition, JsonObject errors)
    {
        if (!schema.FieldsByName.ContainsKey(TagsField))
        {
            errors["tags"] = $"cannot be used with '{schema.Name}'";
        }
        else if (tags.Count > MaxTags)
        {
            errors["tags"] = "cannot query more than 5 tags";
        }
        else if (!TagCharacters().IsMatch(string.Concat(tags)))
        {
            errors["tags"] = "must only contain printable ascii (except `,` and `/`) or valid utf-8";
        }
        else if (tags.Count > 1 && condition is not "and" and not "or")
        {
            errors["tags_cond"] = "must be a either 'and' or 'or' when more than one tag is specified";
        }
    }

    [GeneratedRegex("^[\\u0020-\\u002B\\u002D\\u002E\\u0030-\\u007E\\u0080-\\uFFFF]+$")]
    private static partial Regex TagCharacters();
}

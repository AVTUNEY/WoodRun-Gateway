using System.Text.Json;
using System.Text.RegularExpressions;
using WoodRun.Admin.Entities;

namespace WoodRun.Admin.Paging;

internal sealed partial record TagFilter(IReadOnlyList<string> Tags, bool MatchAll)
{
    public const int MaximumTags = 5;

    public static TagFilter? Parse(string text)
    {
        if (AndPattern().IsMatch(text))
        {
            return new TagFilter(text.Split(','), MatchAll: true);
        }

        return OrPattern().IsMatch(text) ? new TagFilter(text.Split('/'), MatchAll: false) : null;
    }

    public bool? Matches(JsonElement row)
    {
        if (!row.TryGetProperty(AdminEntity.TagsField, out var tags))
        {
            return false;
        }

        if (tags.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        var present = tags.EnumerateArray().Select(static tag => tag.GetString()).ToHashSet(StringComparer.Ordinal);
        return MatchAll ? Tags.All(present.Contains) : Tags.Any(present.Contains);
    }

    [GeneratedRegex(@"^([\x20-\x2B\x2D\x2E\x30-\x7E\u0080-￿]+(?:,|$))+$")]
    private static partial Regex AndPattern();

    [GeneratedRegex(@"^([\x20-\x2B\x2D\x2E\x30-\x7E\u0080-￿]+(?:/|$))+$")]
    private static partial Regex OrPattern();
}

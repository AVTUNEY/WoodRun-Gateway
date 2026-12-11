using System.Globalization;
using System.Text.Json;
using WoodRun.Admin.Entities;

namespace WoodRun.Admin.Paging;

internal static class TargetPager
{
    private const string CreatedAtField = "created_at";
    private const string TargetField = "target";

    public static bool Applies(NestedRelation relation) =>
        relation is { Parent.Name: EntityCatalog.Upstreams, Child.Name: EntityCatalog.Targets };

    public static KeyedPage Page(EntityReader reader, NestedRelation relation, string upstreamId, PageQuery query)
    {
        var latest = LatestPerTarget(reader.ChildrenSortedById(relation.Child, relation.ForeignField, upstreamId));
        var start = ParseOffset(query.OffsetText);
        var size = Math.Min(query.Size, PageQuery.MaximumPageSize);
        var page = latest.Skip(start).Take(size).ToList();
        var next = latest.Count > start + size
            ? (start + size).ToString(CultureInfo.InvariantCulture)
            : null;
        return new KeyedPage(page, next);
    }

    public static IEnumerable<JsonElement> SortedByCreation(IEnumerable<JsonElement> rows) =>
        rows.OrderBy(static row => CreatedAt(row)).ThenBy(static row => EntityReader.IdOf(row), StringComparer.Ordinal);

    public static string TargetOf(JsonElement row) =>
        row.TryGetProperty(TargetField, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString()! : "";

    private static List<JsonElement> LatestPerTarget(IReadOnlyList<JsonElement> rows)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        return [.. SortedByCreation(rows).Reverse().Where(row => seen.Add(TargetOf(row)))];
    }

    private static int ParseOffset(string? text) =>
        int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var offset) && offset > 0 ? offset : 0;

    private static double CreatedAt(JsonElement row) =>
        row.TryGetProperty(CreatedAtField, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDouble() : 0;
}

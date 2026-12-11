using System.Text.Json.Nodes;
using WoodRun.Admin.Http;

namespace WoodRun.Admin.Paging;

internal static class PageBody
{
    public static JsonObject Create(IEnumerable<JsonObject> data, string? offset, string? next)
    {
        var body = new JsonObject { ["data"] = new JsonArray([.. data]) };
        if (offset is not null)
        {
            body["offset"] = offset;
        }

        body["next"] = next;
        return body;
    }

    public static string? CollectionNext(string collection, string? offset, PageQuery query)
    {
        if (offset is null)
        {
            return null;
        }

        var next = $"/{collection}?offset={UriEscaping.Escape(offset)}";
        if (query.TagsText is { } tags)
        {
            next += "&tags=" + UriEscaping.Escape(tags);
        }

        if (query.SizeText is { } size)
        {
            next += "&size=" + size;
        }

        return next;
    }

    public static string? NestedNext(string parentCollection, string rawParentKey, string childCollection, string? offset) =>
        offset is null ? null : $"/{parentCollection}/{rawParentKey}/{childCollection}?offset={UriEscaping.Escape(offset)}";
}

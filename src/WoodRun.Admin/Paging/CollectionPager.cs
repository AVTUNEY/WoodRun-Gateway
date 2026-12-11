using System.Text;
using WoodRun.Admin.Entities;

namespace WoodRun.Admin.Paging;

internal static class CollectionPager
{
    private const char Separator = '|';
    private const string ItemPrefix = "I";
    private const string ForeignPrefix = "F";

    public static KeyedPage? Page(EntityReader reader, AdminEntity entity, PageQuery query)
    {
        var workspace = reader.Snapshot.DefaultWorkspaceId;
        var rows = reader.RowsSortedById(entity)
            .Select(row => new KeyedRow(Key(ItemPrefix, entity.Name, workspace, EntityReader.IdOf(row)), row))
            .OrderBy(static row => row.Key, ByteOrder.Instance)
            .ToList();
        if (query.Tags is not { } tags)
        {
            return KeyedPage.Read(rows, Key(ItemPrefix, entity.Name, workspace, ""), query.Size, query.Offset);
        }

        var page = KeyedPage.Read(rows, Key(ItemPrefix, entity.Name, ""), query.Size, query.Offset);
        var matches = page.Rows.Select(row => (Row: row, Match: tags.Matches(row))).ToList();
        return matches.Any(static match => match.Match is null)
            ? null
            : page with { Rows = [.. matches.Where(static match => match.Match == true).Select(static match => match.Row)] };
    }

    public static KeyedPage PageChildren(EntityReader reader, NestedRelation relation, string parentId, PageQuery query)
    {
        var workspace = reader.Snapshot.DefaultWorkspaceId;
        var child = relation.Child;
        var prefix = Key(ForeignPrefix, child.Name, relation.ForeignField, parentId, workspace, "");
        var rows = reader.ChildrenSortedById(child, relation.ForeignField, parentId)
            .Select(row => new KeyedRow(
                Key(ForeignPrefix, child.Name, relation.ForeignField, parentId, workspace, EntityReader.IdOf(row)),
                row))
            .OrderBy(static row => row.Key, ByteOrder.Instance)
            .ToList();
        return KeyedPage.Read(rows, prefix, query.Size, query.Offset);
    }

    private static byte[] Key(params string[] parts) => Encoding.UTF8.GetBytes(string.Join(Separator, parts));

    private sealed class ByteOrder : IComparer<byte[]>
    {
        public static ByteOrder Instance { get; } = new();

        public int Compare(byte[]? x, byte[]? y) => x.AsSpan().SequenceCompareTo(y);
    }
}

using System.Text.Json;

namespace WoodRun.Admin.Paging;

internal sealed record KeyedPage(IReadOnlyList<JsonElement> Rows, string? Offset)
{
    public static KeyedPage Read(IReadOnlyList<KeyedRow> rows, byte[] prefix, int size, byte[]? start)
    {
        start ??= prefix;
        if (start.AsSpan().SequenceCompareTo(prefix) < 0)
        {
            return new KeyedPage([], null);
        }

        var page = rows.Where(row => row.Key.AsSpan().SequenceCompareTo(start) >= 0).Take(size).ToList();
        var offset = page.Count == size ? OffsetToken.Encode(page[^1].Key) : null;
        return new KeyedPage([.. page.Select(static row => row.Row)], offset);
    }
}

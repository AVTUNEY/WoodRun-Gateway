using System.Globalization;

namespace WoodRun.Router.Snapshot;

internal static class PathSegments
{
    private const string LengthSuffix = "len";

    public static string[] Split(string path)
    {
        var segments = (path.Length > 0 ? path[1..] : "").Split('/');
        var count = segments.Length;
        while (count > 0 && segments[count - 1].Length == 0)
        {
            count--;
        }

        return count == segments.Length ? segments : segments[..count];
    }

    public static bool IsLength(string range) => range == LengthSuffix;

    public static string? Range(string[] segments, string range)
    {
        var underscore = range.IndexOf('_', StringComparison.Ordinal);
        if (underscore < 0)
        {
            return TryIndex(range, out var position) && position + 1 <= segments.Length && position >= 0 ? segments[position] : null;
        }

        var last = segments.Length - 1;
        if (!TryIndex(range[..underscore], out var first) || !TryIndex(range[(underscore + 1)..], out var second)
            || first >= second || first > last || second > last)
        {
            return null;
        }

        return string.Join('/', segments[first..(second + 1)]);
    }

    private static bool TryIndex(string text, out int value) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value);
}

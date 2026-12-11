using WoodRun.Schema.Errors;

namespace WoodRun.Declarative.Errors;

internal static class ErrorDrain
{
    public static IEnumerable<KeyValuePair<ErrorKey, ErrorValue>> Drain(ErrorTree tree)
    {
        var keys = tree.Entries.Select(static entry => entry.Key).ToList();
        keys.Sort(Compare);
        for (var position = keys.Count - 1; position >= 0; position--)
        {
            var key = keys[position];
            if (tree[key] is not { } value)
            {
                continue;
            }

            tree.Set(key, (ErrorValue?)null);
            yield return KeyValuePair.Create(key, value);
        }
    }

    private static int Compare(ErrorKey left, ErrorKey right)
    {
        if (left.IsIndex != right.IsIndex)
        {
            return left.IsIndex ? -1 : 1;
        }

        return left.IsIndex ? left.Index.CompareTo(right.Index) : string.CompareOrdinal(left.Name, right.Name);
    }
}

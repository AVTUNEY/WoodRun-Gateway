using System.Net;

namespace WoodRun.Proxy.Pipeline;

internal static class QueryArguments
{
    private const int MaximumArguments = 100;

    public static Dictionary<string, IReadOnlyList<string>> Parse(string? query)
    {
        var result = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        if (string.IsNullOrEmpty(query))
        {
            return result;
        }

        var count = 0;
        foreach (var part in query.TrimStart('?').Split('&'))
        {
            if (part.Length == 0 || count++ >= MaximumArguments)
            {
                continue;
            }

            var equals = part.IndexOf('=', StringComparison.Ordinal);
            var name = Decode(equals < 0 ? part : part[..equals]);
            if (name.Length == 0)
            {
                continue;
            }

            var value = equals < 0 ? "" : Decode(part[(equals + 1)..]);
            result[name] = result.TryGetValue(name, out var existing) ? [.. existing, value] : [value];
        }

        return result;
    }

    private static string Decode(string text) => WebUtility.UrlDecode(text);
}

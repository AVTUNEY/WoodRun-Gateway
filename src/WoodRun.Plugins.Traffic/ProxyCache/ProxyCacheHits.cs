using System.Globalization;

namespace WoodRun.Plugins.Traffic.ProxyCache;

internal static class ProxyCacheHits
{
    public const string DebugHeader = "WoodRun-Debug";

    private static readonly HashSet<string> _hopByHop = new(StringComparer.OrdinalIgnoreCase)
    {
        "connection", "keep-alive", "proxy-authenticate", "proxy-authorization", "te", "trailers", "transfer-encoding", "upgrade", "content-length",
    };

    private static readonly HashSet<string> _diagnostic = new(StringComparer.Ordinal) { "Age", "X-Cache-Status", "X-Cache-Key" };

    public static IReadOnlyList<KeyValuePair<string, string>> Headers(CachedResponse cached, string key, long now, ProxyCacheConfig config, bool debug)
    {
        var headers = cached.Headers
            .Where(static header => !_hopByHop.Contains(header.Key)
                && !header.Key.Contains("ratelimit-remaining", StringComparison.OrdinalIgnoreCase)
                && !_diagnostic.Contains(header.Key))
            .ToList();
        Add(headers, "age", ((long)Math.Floor((double)(now - cached.Timestamp))).ToString(CultureInfo.InvariantCulture), debug || config.ResponseHeaders.Age);
        Add(headers, "X-Cache-Status", "Hit", debug || config.ResponseHeaders.CacheStatus);
        Add(headers, "X-Cache-Key", key, debug || config.ResponseHeaders.CacheKey);
        return headers;
    }

    public static bool IsEnabled(ProxyCacheConfig config, string name) => name switch
    {
        "X-Cache-Status" => config.ResponseHeaders.CacheStatus,
        "X-Cache-Key" => config.ResponseHeaders.CacheKey,
        _ => config.ResponseHeaders.Age,
    };

    private static void Add(List<KeyValuePair<string, string>> headers, string name, string value, bool enabled)
    {
        if (enabled)
        {
            headers.RemoveAll(header => string.Equals(header.Key, name, StringComparison.OrdinalIgnoreCase));
            headers.Add(new(name, value));
        }
    }
}

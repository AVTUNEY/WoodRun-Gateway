using System.Text.Json.Serialization;

namespace WoodRun.Plugins.Traffic.ProxyCache;

internal sealed record ProxyCacheResponseHeaders
{
    [JsonPropertyName("age")]
    public bool Age { get; init; } = true;

    [JsonPropertyName("X-Cache-Status")]
    public bool CacheStatus { get; init; } = true;

    [JsonPropertyName("X-Cache-Key")]
    public bool CacheKey { get; init; } = true;
}

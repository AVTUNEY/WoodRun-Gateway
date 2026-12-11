namespace WoodRun.Plugins.Traffic.ProxyCache;

internal sealed record CachedResponse(int Status, IReadOnlyList<KeyValuePair<string, string>> Headers, byte[] Body, long Timestamp, double Ttl, int Version, byte[]? RequestBody);

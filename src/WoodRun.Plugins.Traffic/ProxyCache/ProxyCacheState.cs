namespace WoodRun.Plugins.Traffic.ProxyCache;

internal sealed class ProxyCacheState(string key, byte[]? requestBody)
{
    public string Key { get; } = key;

    public byte[]? RequestBody { get; } = requestBody;

    public IReadOnlyList<KeyValuePair<string, string>>? Headers { get; set; }

    public double Ttl { get; set; }
}

namespace WoodRun.Plugins.Traffic.ProxyCache;

internal sealed record ProxyCacheMemory
{
    public string DictionaryName { get; init; } = ProxyCacheSchema.DefaultDictionary;
}

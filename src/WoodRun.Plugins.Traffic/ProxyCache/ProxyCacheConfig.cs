namespace WoodRun.Plugins.Traffic.ProxyCache;

internal sealed record ProxyCacheConfig
{
    public IReadOnlyList<int> ResponseCode { get; init; } = [200, 301, 404];

    public IReadOnlyList<string> RequestMethod { get; init; } = ["GET", "HEAD"];

    public IReadOnlyList<string> ContentType { get; init; } = ["text/plain", "application/json"];

    public long CacheTtl { get; init; } = 300;

    public string Strategy { get; init; } = "memory";

    public bool CacheControl { get; init; }

    public bool? IgnoreUriCase { get; init; }

    public long? StorageTtl { get; init; }

    public ProxyCacheMemory Memory { get; init; } = new();

    public IReadOnlyList<string>? VaryQueryParams { get; init; }

    public IReadOnlyList<string>? VaryHeaders { get; init; }

    public ProxyCacheResponseHeaders ResponseHeaders { get; init; } = new();
}

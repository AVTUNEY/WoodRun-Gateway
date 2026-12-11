using WoodRun.Pdk.Context;
using WoodRun.Pdk.Plugins;

namespace WoodRun.Plugins.Traffic.ProxyCache;

internal sealed class ProxyCachePlugin(ProxyCacheConfig config, ProxyCacheStore store, TimeProvider time) : IPluginHandler, IAccessPhase, IHeaderFilterPhase, IBodyFilterPhase
{
    private const int CacheVersion = 1;
    private const string StatusHeader = "X-Cache-Status";
    private const string KeyHeader = "X-Cache-Key";

    public async ValueTask AccessAsync(PluginContext context)
    {
        var directives = CacheControl.Parse(context.Request.GetHeader("Cache-Control"));
        if (!config.RequestMethod.Contains(context.Request.Method)
            || (config.CacheControl && (CacheControl.Has(directives, "no-store") || CacheControl.Has(directives, "no-cache"))))
        {
            SetHeader(context, StatusHeader, "Bypass");
            return;
        }

        var key = ProxyCacheKey.Build(context, config);
        SetHeader(context, KeyHeader, key);
        if (store.Fetch(key) is not { } cached)
        {
            if (config.CacheControl && CacheControl.Has(directives, "only-if-cached"))
            {
                context.Response.Exit(504);
                return;
            }

            Signal(context, new ProxyCacheState(key, await context.Request.GetRawBodyAsync(context.Http.RequestAborted)), "Miss");
            return;
        }

        if (cached.Version != CacheVersion || IsStale(directives, cached))
        {
            Signal(context, new ProxyCacheState(key, null), cached.Version != CacheVersion ? "Bypass" : "Refresh");
            return;
        }

        context.Response.ExitFromCache(cached.Status, cached.Body, ProxyCacheHits.Headers(cached, key, Now(), config, IsDebug(context)));
    }

    public void HeaderFilter(PluginContext context)
    {
        if (context.GetPluginState<ProxyCacheState>(this) is not { } state)
        {
            return;
        }

        var directives = CacheControl.Parse(context.Response.GetHeader("Cache-Control"));
        if (CacheableResponse.Check(context, config, directives, Now()))
        {
            state.Headers = [.. context.Http.Response.Headers.SelectMany(static header => header.Value.Select(value => new KeyValuePair<string, string>(header.Key, value ?? "")))];
            state.Ttl = config.CacheControl ? CacheControl.ResourceTtl(directives, context.Response.GetHeader("Expires"), Now()) : config.CacheTtl;
            return;
        }

        SetHeader(context, StatusHeader, "Bypass");
        context.SetPluginState(this, null);
    }

    public ReadOnlyMemory<byte> FilterBody(PluginContext context, ReadOnlyMemory<byte> body)
    {
        if (context.GetPluginState<ProxyCacheState>(this) is { Headers: { } headers } state)
        {
            var cached = new CachedResponse(context.Response.Status, headers, body.ToArray(), Now(), state.Ttl, CacheVersion, state.RequestBody);
            store.Store(state.Key, cached, config.StorageTtl ?? (config.CacheControl ? state.Ttl : config.CacheTtl));
        }

        return body;
    }

    private bool IsStale(Dictionary<string, object> directives, CachedResponse cached)
    {
        var age = Now() - cached.Timestamp;
        if (!config.CacheControl)
        {
            return age > config.CacheTtl;
        }

        return (CacheControl.Number(directives, "max-age") is { } maxAge && age > maxAge)
            || (CacheControl.Number(directives, "max-stale") is { } maxStale && age - cached.Ttl > maxStale)
            || (CacheControl.Number(directives, "min-fresh") is { } minFresh && cached.Ttl - age < minFresh);
    }

    private void Signal(PluginContext context, ProxyCacheState state, string status)
    {
        context.SetPluginState(this, state);
        SetHeader(context, StatusHeader, status);
    }

    private void SetHeader(PluginContext context, string name, string value)
    {
        if (IsDebug(context) || ProxyCacheHits.IsEnabled(config, name))
        {
            context.Response.SetHeader(name, value);
        }
    }

    private static bool IsDebug(PluginContext context) => context.Request.GetHeader(ProxyCacheHits.DebugHeader) is not null;

    private long Now() => time.GetUtcNow().ToUnixTimeSeconds();
}

using WoodRun.Pdk.Context;

namespace WoodRun.Plugins.Traffic.ProxyCache;

internal static class CacheableResponse
{
    public static bool Check(PluginContext context, ProxyCacheConfig config, Dictionary<string, object> directives, long now)
    {
        if (!config.ResponseCode.Contains(context.Response.Status))
        {
            return false;
        }

        var contentType = context.Response.GetHeader("Content-Type");
        if (string.IsNullOrEmpty(contentType) || MediaType.Parse(contentType) is not { } actual
            || !config.ContentType.Any(expected => MediaType.Parse(expected) is { } wanted && wanted.Matches(actual)))
        {
            return false;
        }

        if (config.CacheControl && (CacheControl.Has(directives, "private") || CacheControl.Has(directives, "no-store") || CacheControl.Has(directives, "no-cache")))
        {
            return false;
        }

        return !config.CacheControl || CacheControl.ResourceTtl(directives, context.Response.GetHeader("Expires"), now) > 0;
    }
}

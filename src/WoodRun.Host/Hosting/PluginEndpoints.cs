using Microsoft.AspNetCore.Http;
using WoodRun.Admin.Node;
using WoodRun.Core.Snapshots;
using WoodRun.Pdk.Plugins;
using WoodRun.Plugins.Observability.Prometheus;
using WoodRun.Plugins.Traffic.ProxyCache;

namespace WoodRun.Host.Hosting;

internal static class PluginEndpoints
{
    private const string MetricsPath = "/metrics";
    private const string ProxyCachePath = "/proxy-cache";
    private const string CacheKeyPath = "/proxy-cache/:cache_key";
    private const string PluginCacheKeyPath = "/proxy-cache/:plugin_id/caches/:cache_key";
    private const string CacheKey = "cache_key";
    private const string PluginId = "plugin_id";

    public static void Register(GatewayNode node, IEnumerable<IPluginDefinition> definitions)
    {
        var loaded = definitions.ToList();
        if (loaded.OfType<PrometheusDefinition>().FirstOrDefault() is { } prometheus)
        {
            node.Extensions.Add(new ExtensionEndpoint(HttpMethods.Get, MetricsPath, context => WriteMetricsAsync(context, prometheus.Exporter), OnAdmin: true, OnStatus: true));
        }

        if (loaded.OfType<ProxyCacheDefinition>().FirstOrDefault() is { } proxyCache)
        {
            RegisterProxyCache(node, new ProxyCacheAdmin(proxyCache));
        }

        if (loaded.OfType<WoodRun.Plugins.Traffic.Acme.AcmeDefinition>().FirstOrDefault() is { } acme)
        {
            AcmeEndpoints.Register(node, new WoodRun.Plugins.Traffic.Acme.AcmeAdmin(acme));
        }
    }

    private static void RegisterProxyCache(GatewayNode node, ProxyCacheAdmin admin)
    {
        ConfigSnapshot Current() => node.Snapshots.Current;
        Admin(node, HttpMethods.Delete, ProxyCachePath, _ => admin.PurgeAll(Current()));
        Admin(node, HttpMethods.Get, CacheKeyPath, context => admin.Find(Current(), Parameter(context, CacheKey)));
        Admin(node, HttpMethods.Delete, CacheKeyPath, context => admin.Purge(Current(), Parameter(context, CacheKey)));
        Admin(node, HttpMethods.Get, PluginCacheKeyPath, context => admin.FindForPlugin(Current(), Parameter(context, PluginId), Parameter(context, CacheKey)));
        Admin(node, HttpMethods.Delete, PluginCacheKeyPath, context => admin.PurgeForPlugin(Current(), Parameter(context, PluginId), Parameter(context, CacheKey)));
    }

    private static void Admin(GatewayNode node, string method, string path, Func<HttpContext, ProxyCacheAdminResult> handle) =>
        node.Extensions.Add(new ExtensionEndpoint(method, path, context => WriteAsync(context, handle(context)), OnAdmin: true, OnStatus: false));

    private static Task WriteAsync(HttpContext context, ProxyCacheAdminResult result) => result switch
    {
        { Body: { } body } => ExtensionResponse.JsonAsync(context, result.Status, body),
        { Status: StatusCodes.Status500InternalServerError } => ExtensionResponse.UnexpectedAsync(context),
        { Status: >= StatusCodes.Status400BadRequest } => ExtensionResponse.ErrorPageAsync(context, result.Status),
        _ => ExtensionResponse.EmptyAsync(context, result.Status),
    };

    private static string Parameter(HttpContext context, string name) => context.Request.RouteValues[name] as string ?? "";

    private static Task WriteMetricsAsync(HttpContext context, PrometheusExporter exporter)
    {
        context.Response.ContentType = PrometheusExporter.ContentType;
        return context.Response.WriteAsync(exporter.Collect(), context.RequestAborted);
    }
}

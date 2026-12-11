using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using WoodRun.Proxy.Connections;
using WoodRun.Proxy.Pipeline;
using WoodRun.Proxy.Snapshots;
using Yarp.ReverseProxy.Forwarder;

namespace WoodRun.Proxy;

public static class ProxyPipeline
{
    public const string LogCategory = "woodrun.proxy";

    public static IServiceCollection AddWoodRunProxy(this IServiceCollection services) => services.AddHttpForwarder();

    public static IApplicationBuilder UseWoodRunProxy(this IApplicationBuilder app, ProxySnapshotProvider snapshots, ProxyOptions options, TimeProvider? time = null)
    {
        ArgumentNullException.ThrowIfNull(app);
        var forwarder = app.ApplicationServices.GetRequiredService<IHttpForwarder>();
        var client = new HttpMessageInvoker(UpstreamHandlerFactory.Create());
        var logger = app.ApplicationServices.GetRequiredService<ILoggerFactory>().CreateLogger(LogCategory);
        var dependencies = new UpstreamDependencies(forwarder, client, snapshots.Resolver, logger);
        var middleware = new ProxyMiddleware(snapshots, options, dependencies);
        app.Run(middleware.InvokeAsync);
        return app;
    }
}

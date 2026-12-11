using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Connections;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using WoodRun.Admin.Http;
using WoodRun.Admin.Node;

namespace WoodRun.Admin;

public static class AdminPipeline
{
    public static IApplicationBuilder UseWoodRunAdminApi(this IApplicationBuilder app, GatewayNode node)
    {
        ArgumentNullException.ThrowIfNull(app);
        ArgumentNullException.ThrowIfNull(node);
        var router = new AdminRouter(node);
        var headers = Headers(node, ResponseHeaderOptions.AdminRequestIdHeader, cors: true);
        app.Use(headers.InvokeAsync);
        app.Use((context, next) => CountAsync(node, context, next));
        app.Use(BodyContentTypeFilter.InvokeAsync);
        app.Run(context => GuardAsync(context, router.RouteAsync));
        return app;
    }

    public static IApplicationBuilder UseWoodRunStatusApi(this IApplicationBuilder app, GatewayNode node)
    {
        ArgumentNullException.ThrowIfNull(app);
        ArgumentNullException.ThrowIfNull(node);
        var router = new AdminRouter(node);
        var headers = Headers(node, ResponseHeaderOptions.StatusRequestIdHeader, cors: false);
        app.Use(headers.InvokeAsync);
        app.Use((context, next) => CountAsync(node, context, next));
        app.Run(context => GuardAsync(context, router.RouteStatusAsync));
        return app;
    }

    public static ListenOptions TrackWoodRunConnections(this ListenOptions listenOptions, GatewayNode node)
    {
        ArgumentNullException.ThrowIfNull(listenOptions);
        ArgumentNullException.ThrowIfNull(node);
        listenOptions.Use(next => async connection =>
        {
            node.Statistics.ConnectionOpened();
            try
            {
                await next(connection);
            }
            finally
            {
                node.Statistics.ConnectionClosed();
            }
        });
        return listenOptions;
    }

    private static ResponseHeaders Headers(GatewayNode node, string requestIdHeader, bool cors) => new(
        new ResponseHeaderOptions
        {
            RequestIdHeader = requestIdHeader,
            ServerToken = node.Info.ServerToken,
            Cors = cors,
            AllowedOrigins = node.Info.AllowedOrigins,
        },
        node.Time);

    private static async Task CountAsync(GatewayNode node, HttpContext context, RequestDelegate next)
    {
        node.Statistics.RequestStarted();
        try
        {
            await next(context);
        }
        finally
        {
            node.Statistics.RequestFinished();
        }
    }

    private static async Task GuardAsync(HttpContext context, RequestDelegate route)
    {
        try
        {
            await route(context);
        }
        catch (Exception) when (!context.Response.HasStarted && !context.RequestAborted.IsCancellationRequested)
        {
            context.Response.Clear();
            await AdminResponse.UnexpectedAsync(context);
        }
    }
}

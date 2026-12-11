using Microsoft.AspNetCore.Http;
using WoodRun.Pdk.Context;
using WoodRun.Proxy.Plugins;
using WoodRun.Proxy.Snapshots;

namespace WoodRun.Proxy.Pipeline;

internal sealed class ProxyMiddleware(ProxySnapshotProvider snapshots, ProxyOptions options, UpstreamDependencies dependencies)
{
    private const string NoRoute = "no Route matched with those values";
    private const string NoService = "no Service found with those values";

    public Task InvokeAsync(HttpContext context)
    {
        var exchange = new ProxyExchange(context, options, snapshots.Current);
        exchange.Timing = Timing.RequestDebugHeaders.Authorize(exchange);
        if (!exchange.Snapshot.Plugins.IsEmpty)
        {
            StartPlugins(exchange);
        }

        return exchange.Timing is null && exchange.Plugins?.HasLogPlugins != true
            ? ProcessAsync(exchange)
            : ProcessAndLogAsync(exchange);
    }

    private async Task ProcessAndLogAsync(ProxyExchange exchange)
    {
        await ProcessAsync(exchange);
        var timing = exchange.Timing;
        var finished = timing is null ? 0 : System.Diagnostics.Stopwatch.GetTimestamp();
        timing?.Enter("log");
        if (exchange.Plugins is { HasLog: true } run)
        {
            await PluginLogPhase.RunAsync(exchange, run);
        }

        timing?.Leave();
        timing?.WriteLog(exchange, dependencies.Logger, finished);
    }

    private void StartPlugins(ProxyExchange exchange)
    {
        var context = exchange.Context;
        var chains = exchange.Snapshot.Plugins;
        var run = new PluginRun(new PluginContext(context, exchange.Snapshot.Config, exchange.RequestId, exchange.ClientIp), chains, dependencies.Logger, dependencies.Time, exchange.Timing);
        if (options.Tracing is { } tracing)
        {
            run.Context.Spans = new Pdk.Tracing.Instrumentation.RequestSpans(tracing, run.Context);
        }

        run.Context.Log.StartedAtMilliseconds = dependencies.Time.GetUtcNow().ToUnixTimeMilliseconds();
        exchange.Plugins = run;
        if (run.HasLogPlugins)
        {
            exchange.Tries = new TryRecorder(dependencies.Time);
            exchange.RequestSize = MessageSizes.Request(context.Request);
        }
    }

    private Task ProcessAsync(ProxyExchange exchange)
    {
        exchange.Timing?.Enter("rewrite");
        if (exchange.Plugins is { } plugins)
        {
            if (plugins.HasRewritePlugins)
            {
                return RewriteAsync(exchange, plugins);
            }

            plugins.BeginRewrite();
            plugins.EndRewrite();
        }

        exchange.Timing?.Leave();
        return RouteAsync(exchange);
    }

    private async Task RewriteAsync(ProxyExchange exchange, PluginRun run)
    {
        await run.RewriteAsync();
        exchange.Timing?.Leave();
        if (run.Context.Exit is { } exit)
        {
            await GatewayResponses.FlushAsync(exchange, exit);
            return;
        }

        await RouteAsync(exchange);
    }

    private Task RouteAsync(ProxyExchange exchange)
    {
        var timing = exchange.Timing;
        exchange.Plugins?.StartAccess();
        timing?.BeginAccess();
        var router = exchange.Snapshot.Router;
        timing?.Enter("router");
        var routerSpan = exchange.Plugins?.Context.Spans?.Begin("router", "woodrun.router");
        var match = router.Execute(RouteRequestReader.Read(exchange.Context, options, exchange.ClientIp, router.Fields));
        routerSpan?.Dispose();
        timing?.Leave();
        if (match is null)
        {
            return GatewayResponses.ErrorAsync(exchange, StatusCodes.Status404NotFound, NoRoute);
        }

        exchange.Match = match;
        timing?.WorkspaceId = exchange.Snapshot.Config.DefaultWorkspaceId;

        exchange.Forwarded = ForwardedValues.Compute(exchange.Context, options, match);
        return ProcessRouteAsync(exchange);
    }

    private async Task ProcessRouteAsync(ProxyExchange exchange)
    {
        if (ProtocolGate.Check(exchange) is { } exit)
        {
            await exit;
            return;
        }

        exchange.Tries?.Prepare();
        if (exchange.Plugins is { } access)
        {
            exchange.Timing?.Enter("plugins");
            await AccessAsync(exchange, access);
            exchange.Timing?.Leave();
        }

        if (exchange.Plugins?.Context.Exit is { } accessExit)
        {
            await GatewayResponses.FlushAsync(exchange, accessExit);
            return;
        }

        var match = exchange.Match!;
        if (match.Service is not { } service)
        {
            await GatewayResponses.ErrorAsync(exchange, StatusCodes.Status503ServiceUnavailable, NoService);
            return;
        }

        var targeted = exchange.Plugins?.Context.Overrides.TargetHost is not null;
        var balancer = !targeted && match.UpstreamUrl.Type == Core.Tools.HostnameType.Name ? exchange.Snapshot.Balancers.Find(service.Host) : null;
        await new UpstreamCall(exchange, service, balancer, dependencies).RunAsync();
    }

    private static ValueTask AccessAsync(ProxyExchange exchange, PluginRun run)
    {
        var match = exchange.Match!;
        run.Context.Route = match.Route;
        run.Context.Service = match.Service;
        run.Context.UriCaptures = match.UriCaptures;
        run.Context.MatchedUpstreamUri = UriEscaper.Escape(match.UpstreamUri);
        return RunAccessAsync(run, exchange.Snapshot.Plugins.For(match.Route, match.Service));
    }

    private static async ValueTask RunAccessAsync(PluginRun run, RoutePlugins plugins)
    {
        await run.AccessAsync(plugins);
        run.EndAccess();
    }
}

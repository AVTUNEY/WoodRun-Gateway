using Microsoft.AspNetCore.Http;
using WoodRun.Proxy.Connections;
using WoodRun.Proxy.Plugins;
using Yarp.ReverseProxy.Forwarder;

namespace WoodRun.Proxy.Pipeline;

internal sealed class UpstreamRequestTransformer(ProxyExchange exchange, UpstreamPlan plan, string upstreamPathAndQuery) : HttpTransformer
{
    public override ValueTask TransformRequestAsync(HttpContext httpContext, HttpRequestMessage proxyRequest, string destinationPrefix, CancellationToken cancellationToken)
    {
        UpstreamHeaders.Prepare(exchange);
        RequestHeaderCopier.Copy(httpContext, exchange, proxyRequest);
        proxyRequest.RequestUri = new Uri(destinationPrefix + upstreamPathAndQuery, UriKind.Absolute);
        proxyRequest.Version = plan.HttpVersion;
        proxyRequest.VersionPolicy = HttpVersionPolicy.RequestVersionExact;
        proxyRequest.Options.Set(UpstreamPlan.OptionKey, plan);
        UpstreamHeaders.Write(exchange, plan.HttpVersion.Major == 2, proxyRequest.Headers);
        proxyRequest.Headers.Host = plan.HostHeader;
        exchange.UpstreamStartedAt = System.Diagnostics.Stopwatch.GetTimestamp();
        return ValueTask.CompletedTask;
    }

    public override async ValueTask<bool> TransformResponseAsync(HttpContext httpContext, HttpResponseMessage? proxyResponse, CancellationToken cancellationToken)
    {
        exchange.UpstreamHeadersAt = System.Diagnostics.Stopwatch.GetTimestamp();
        var copy = await base.TransformResponseAsync(httpContext, proxyResponse, cancellationToken);
        if (proxyResponse is null)
        {
            return copy;
        }

        exchange.Proxied = true;
        exchange.Tries?.Answered((int)proxyResponse.StatusCode);
        await CaptureAsync(proxyResponse, copy, cancellationToken);
        exchange.Timing?.BeginHeaders();
        ResponseHeaderFilter.Apply(exchange, proxyResponse);
        exchange.Timing?.BufferedPluginPhase(exchange.Plugins?.Context.IsBufferedProxying == true);
        exchange.Plugins?.HeaderFilter();
        ResponseHeaderFilter.AddProxiedHeaders(exchange);
        NginxCharset.Apply(httpContext.Response, exchange.Options.Charset);
        exchange.Timing?.FinishHeaders(exchange);
        if (exchange.Plugins is { Context.HeaderFilterExited: true })
        {
            return false;
        }

        return await WriteBodyAsync(httpContext.Response, proxyResponse, copy, cancellationToken);
    }

    private async ValueTask CaptureAsync(HttpResponseMessage proxyResponse, bool copy, CancellationToken cancellationToken)
    {
        if (exchange.Plugins is not { } plugins)
        {
            return;
        }

        plugins.Context.UpstreamResponse = proxyResponse;
        if (copy && plugins.Context.IsBufferedProxying)
        {
            using var body = exchange.Timing?.Measure("body_filter");
            plugins.Context.BufferedBody = await proxyResponse.Content.ReadAsByteArrayAsync(cancellationToken);
            plugins.Context.UpstreamTrailers = proxyResponse.TrailingHeaders;
        }
    }

    private async ValueTask<bool> WriteBodyAsync(HttpResponse response, HttpResponseMessage proxyResponse, bool copy, CancellationToken cancellationToken)
    {
        var plugins = exchange.Plugins;
        using (exchange.Timing?.Measure("body_filter"))
        {
            if (!copy || plugins is null)
            {
                return copy;
            }
        }

        if (plugins.Context.BufferedBody is { } buffered)
        {
            await FilteredBody.WriteAsync(response, buffered, plugins, cancellationToken);
            return false;
        }

        if (!plugins.HasBodyFilters)
        {
            return copy;
        }

        if (plugins.HasStreamingBodyFilters)
        {
            await StreamedBody.WriteAsync(response, proxyResponse, plugins, cancellationToken);
        }
        else
        {
            await FilteredBody.WriteAsync(response, proxyResponse, plugins, cancellationToken);
        }

        return false;
    }
}

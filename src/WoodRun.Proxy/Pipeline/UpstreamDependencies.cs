using Microsoft.Extensions.Logging;
using WoodRun.Proxy.Connections;
using Yarp.ReverseProxy.Forwarder;

namespace WoodRun.Proxy.Pipeline;

internal sealed class UpstreamDependencies(IHttpForwarder forwarder, HttpMessageInvoker client, UpstreamResolver resolver, ILogger logger, TimeProvider? time = null)
{
    public TimeProvider Time { get; } = time ?? TimeProvider.System;

    public UpstreamResolver Resolver { get; } = resolver;

    public ILogger Logger { get; } = logger;

    public PoolHostNames PoolNames { get; } = new();

    public async ValueTask<ForwarderError> Forward(ProxyExchange exchange, UpstreamPlan plan)
    {
        var context = exchange.Context;
        var overrides = exchange.Plugins?.Context.Overrides;
        var target = UriEscaper.Escape(overrides?.Path ?? exchange.Match!.UpstreamUri) + QuerySuffix(context, overrides?.Query);
        exchange.Tries?.Forwarding(target);
        var config = new ForwarderRequestConfig
        {
            ActivityTimeout = plan.ReadTimeout,
            Version = plan.HttpVersion,
            VersionPolicy = HttpVersionPolicy.RequestVersionExact,
        };
        return await forwarder.SendAsync(context, plan.DestinationPrefix, client, config, new UpstreamRequestTransformer(exchange, plan, target));
    }

    private static string QuerySuffix(Microsoft.AspNetCore.Http.HttpContext context, string? changedQuery)
    {
        var target = ForwardedValues.RawTarget(context);
        if (changedQuery is not null)
        {
            return changedQuery.Length > 0 || target.EndsWith('?') ? "?" + changedQuery : "";
        }

        var query = target.IndexOf('?', StringComparison.Ordinal);
        return query < 0 ? "" : target[query..];
    }
}

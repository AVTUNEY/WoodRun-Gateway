using System.Diagnostics;
using Microsoft.AspNetCore.Http;
using WoodRun.Pdk.Logging;
using WoodRun.Proxy.Pipeline;

namespace WoodRun.Proxy.Plugins;

internal static class RequestLogs
{
    public static void Fill(ProxyExchange exchange, RequestLog log)
    {
        var now = Stopwatch.GetTimestamp();
        var proxied = exchange.UpstreamStartedAt is not null;
        log.RequestMilliseconds = Math.Round(Stopwatch.GetElapsedTime(exchange.StartedAt, now).TotalMilliseconds);
        log.GatewayLatency = ProxyExchange.Milliseconds(exchange.StartedAt, exchange.UpstreamStartedAt ?? now) - (proxied ? 0 : log.PluginWaitingTime ?? 0);
        log.WaitingTime = proxied ? ProxyExchange.Milliseconds(exchange.UpstreamStartedAt!.Value, exchange.UpstreamHeadersAt ?? now) : log.PluginWaitingTime;
        log.ReceiveTime = proxied && exchange.UpstreamHeadersAt is { } headersAt ? ProxyExchange.Milliseconds(headersAt, now) : 0;
        log.UpstreamUri = UpstreamUri(exchange);
        log.UpstreamStatus = exchange.Tries?.Statuses ?? "";
        log.Tries = exchange.Tries is { } recorder && (recorder.Prepared || recorder.Tries.Count > 0) ? recorder.Tries : null;
        log.ServerPort = ForwardedValues.ServerPort(exchange.Context, exchange.Options);
        log.RequestSize = exchange.RequestSize;
        log.ResponseSize = MessageSizes.Response(exchange.Context.Response);
    }

    private static string UpstreamUri(ProxyExchange exchange)
    {
        if (exchange.Tries is { UpstreamUri.Length: > 0 } tries)
        {
            return tries.UpstreamUri;
        }

        if (exchange.Match is not { } match)
        {
            return "";
        }

        var context = exchange.Plugins!.Context;
        var uri = UriEscaper.Escape(context.Overrides.Path ?? match.UpstreamUri);
        var query = context.Request.RawQuery;
        return ForwardedValues.RawTarget(exchange.Context).EndsWith('?') ? uri + "?" : query.Length > 0 ? uri + "?" + query : uri;
    }
}

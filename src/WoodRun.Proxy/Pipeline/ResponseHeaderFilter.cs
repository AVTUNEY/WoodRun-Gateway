using System.Diagnostics;
using System.Globalization;

namespace WoodRun.Proxy.Pipeline;

internal static class ResponseHeaderFilter
{
    private const string ProxyHttpVersion = "1.1";
    private const string Grpc = "grpc";
    private const string Grpcs = "grpcs";

    public static void Apply(ProxyExchange exchange, HttpResponseMessage upstream)
    {
        var headers = exchange.Context.Response.Headers;
        var options = exchange.Options;
        var connection = upstream.Headers.Connection.Count > 0 ? string.Join(", ", upstream.Headers.Connection) : "";
        if (connection is not ("" or "keep-alive" or "close" or "upgrade"))
        {
            foreach (var name in HeaderLists.Tokens(connection).Where(static name => name is not ("close" or "upgrade" or "keep-alive")))
            {
                headers.Remove(name);
            }
        }

        if (upstream.Headers.Upgrade.Count > 0 && !string.Equals(upstream.Headers.Upgrade.ToString(), exchange.UpstreamUpgrade, StringComparison.OrdinalIgnoreCase))
        {
            headers.Remove("Upgrade");
        }

        if (exchange.UpstreamTe.Length == 0 && upstream.Headers.Trailer.Count > 0)
        {
            headers.Remove("Trailer");
        }

        if (options.IsEnabled(ProxyHeaderNames.UpstreamStatus))
        {
            headers[ProxyHeaderNames.UpstreamStatus] = ((int)upstream.StatusCode).ToString(CultureInfo.InvariantCulture);
        }

        if (exchange.HashCookie is { } cookie)
        {
            headers.SetCookie = Microsoft.Extensions.Primitives.StringValues.Concat(headers.SetCookie, cookie);
        }
    }

    public static void AddProxiedHeaders(ProxyExchange exchange)
    {
        var headers = exchange.Context.Response.Headers;
        var options = exchange.Options;
        var sent = exchange.UpstreamStartedAt ?? exchange.StartedAt;
        var received = exchange.UpstreamHeadersAt ?? Stopwatch.GetTimestamp();
        if (options.IsEnabled(ProxyHeaderNames.UpstreamLatency))
        {
            headers[ProxyHeaderNames.UpstreamLatency] = ProxyExchange.Milliseconds(sent, received).ToString(CultureInfo.InvariantCulture);
        }

        if (options.IsEnabled(ProxyHeaderNames.ProxyLatency))
        {
            headers[ProxyHeaderNames.ProxyLatency] = ProxyExchange.Milliseconds(exchange.StartedAt, sent).ToString(CultureInfo.InvariantCulture);
        }

        if (options.IsEnabled(ProxyHeaderNames.Via))
        {
            var scheme = exchange.Match?.UpstreamScheme;
            var version = scheme is Grpc or Grpcs ? "2" : ProxyHttpVersion;
            var ours = version + " " + options.ServerToken;
            headers.Via = headers.Via.Count > 0 ? headers.Via[0] + ", " + ours : ours;
        }

        if (headers.Server.Count == 0 && options.IsEnabled(ProxyHeaderNames.Server))
        {
            headers.Server = options.ServerToken;
        }

        if (options.IsEnabled(ProxyHeaderNames.RequestId))
        {
            headers[ProxyHeaderNames.RequestId] = exchange.RequestId;
        }
    }
}

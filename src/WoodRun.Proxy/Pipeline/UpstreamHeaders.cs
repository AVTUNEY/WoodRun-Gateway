using Microsoft.AspNetCore.Http;

namespace WoodRun.Proxy.Pipeline;

internal static class UpstreamHeaders
{
    private const string Websocket = "websocket";
    private const string Trailers = "trailers";
    private const string KeepAlive = "keep-alive";

    public static void Write(ProxyExchange exchange, bool http2, System.Net.Http.Headers.HttpRequestHeaders headers)
    {
        var request = exchange.Context.Request;
        var forwarded = exchange.Forwarded!;
        var remote = exchange.ClientIp?.ToString() ?? "";
        var realIpRemote = ClientAddresses.Connection(exchange.Context)?.ToString() ?? "";
        Add(headers, "TE", exchange.UpstreamTe);
        Add(headers, "Via", Via(request.Protocol, exchange.Options, request.Headers.Via));
        if (!http2)
        {
            Add(headers, "Upgrade", exchange.UpstreamUpgrade);
            Add(headers, "Connection", exchange.UpstreamUpgrade.Length > 0 ? "keep-alive, Upgrade" : KeepAlive);
        }

        var forwardedFor = request.Headers["X-Forwarded-For"];
        Add(headers, "X-Forwarded-For", forwardedFor.Count > 0 ? forwardedFor[0] + ", " + realIpRemote : remote);
        Add(headers, "X-Forwarded-Proto", forwarded.Proto);
        Add(headers, "X-Forwarded-Host", forwarded.Host);
        Add(headers, "X-Forwarded-Port", forwarded.Port);
        Add(headers, "X-Forwarded-Path", forwarded.Path);
        Add(headers, "X-Forwarded-Prefix", forwarded.Prefix ?? "");
        Add(headers, "X-Real-IP", remote);
        if (exchange.Options.IsEnabledUpstream(ProxyHeaderNames.RequestId))
        {
            Add(headers, ProxyHeaderNames.RequestId, exchange.RequestId);
        }
    }

    public static void Prepare(ProxyExchange exchange)
    {
        var headers = exchange.Context.Request.Headers;
        exchange.UpstreamUpgrade = string.Equals(headers.Upgrade.ToString(), Websocket, StringComparison.OrdinalIgnoreCase) ? Websocket : "";
        exchange.UpstreamTe = headers.TryGetValue("TE", out var te) ? TeOf(te.ToString()) : "";
    }

    public static HashSet<string>? ConnectionListed(HttpRequest request, ProxyExchange exchange)
    {
        var connection = request.Headers.Connection;
        if (connection.Count == 0 || connection.ToString() is KeepAlive or "close" or "upgrade")
        {
            return null;
        }

        var listed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var name in HeaderLists.Tokens(connection.ToString()))
        {
            if (name != "content-length" && (name != "upgrade" || exchange.UpstreamUpgrade.Length == 0))
            {
                listed.Add(name);
            }
        }

        return listed;
    }

    private static string Via(string protocol, ProxyOptions options, Microsoft.Extensions.Primitives.StringValues incoming)
    {
        var ours = protocol switch
        {
            "HTTP/2" => options.ViaHttp2,
            "HTTP/3" => options.ViaHttp3,
            "HTTP/1.0" => options.ViaHttp10,
            _ => options.ViaHttp11,
        };
        return incoming.Count > 0 ? incoming[0] + ", " + ours : ours;
    }

    private static string TeOf(string te) =>
        te == Trailers || HeaderLists.Contains(te, Trailers) ? Trailers : "";


    private static void Add(System.Net.Http.Headers.HttpRequestHeaders headers, string name, string value)
    {
        if (value.Length > 0)
        {
            headers.TryAddWithoutValidation(name, value);
        }
    }
}

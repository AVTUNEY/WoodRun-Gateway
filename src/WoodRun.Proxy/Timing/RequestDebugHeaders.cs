using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;
using WoodRun.Proxy.Pipeline;

namespace WoodRun.Proxy.Timing;

internal static class RequestDebugHeaders
{
    public const string Output = "X-WoodRun-Request-Debug-Output";
    private const string Filter = "X-WoodRun-Request-Debug";
    private const string Token = "X-WoodRun-Request-Debug-Token";
    private const string Log = "X-WoodRun-Request-Debug-Log";

    public static RequestTiming? Authorize(ProxyExchange exchange)
    {
        if (exchange.Options.RequestDebug is not { } access)
        {
            return null;
        }

        var headers = exchange.Context.Request.Headers;
        var filter = Take(headers, Filter);
        var token = Take(headers, Token);
        var log = Take(headers, Log);
        if (filter.Count == 0 || filter[0] != "*")
        {
            return null;
        }

        var loopback = exchange.ClientIp is { } ip && IPAddress.IsLoopback(ip);
        if (!loopback && (token.Count == 0 || !access.Matches(token[0])))
        {
            return null;
        }

        return new RequestTiming(exchange.RequestId, loopback, log.Count > 0 && log[0] == "true", exchange.Snapshot.Plugins.ActiveOperations);
    }

    private static StringValues Take(IHeaderDictionary headers, string name)
    {
        if (headers.TryGetValue(name, out var value))
        {
            headers.Remove(name);
        }

        return value;
    }
}

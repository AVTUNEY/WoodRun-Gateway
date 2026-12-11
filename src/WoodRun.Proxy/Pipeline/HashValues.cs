using Microsoft.AspNetCore.Http;
using WoodRun.Core.Entities;

namespace WoodRun.Proxy.Pipeline;

internal static class HashValues
{
    public static string Compute(ProxyExchange exchange, Upstream upstream)
    {
        var first = Identifier(exchange, upstream, upstream.HashOn, upstream.HashOnHeader, upstream.HashOnQueryArg, upstream.HashOnUriCapture);
        if (first is not null || upstream.HashOn is null or HashInput.None)
        {
            return first ?? "";
        }

        return upstream.HashFallback is null or HashInput.None
            ? ""
            : Identifier(exchange, upstream, upstream.HashFallback, upstream.HashFallbackHeader, upstream.HashFallbackQueryArg, upstream.HashFallbackUriCapture) ?? "";
    }

    private static string? Identifier(ProxyExchange exchange, Upstream upstream, HashInput? input, string? header, string? queryArgument, string? capture)
    {
        var request = exchange.Context.Request;
        return input switch
        {
            HashInput.Ip => exchange.ClientIp?.ToString(),
            HashInput.Header when header is not null => request.Headers.TryGetValue(header, out var values) && values.Count > 0 ? string.Join(", ", values.OfType<string>()) : null,
            HashInput.Cookie when upstream.HashOnCookie is { } name => request.Cookies[name] ?? NewCookie(exchange, upstream, name),
            HashInput.Path => request.Path.Value,
            HashInput.QueryArg when queryArgument is not null => QueryArguments.Parse(request.QueryString.Value).TryGetValue(queryArgument, out var arguments) ? arguments[0] : null,
            HashInput.UriCapture when capture is not null => exchange.Match?.UriCaptures?.GetValueOrDefault(capture),
            _ => null,
        };
    }

    private static string NewCookie(ProxyExchange exchange, Upstream upstream, string name)
    {
        var value = Guid.NewGuid().ToString();
        exchange.HashCookie = $"{name}={value}; Path={upstream.HashOnCookiePath ?? "/"}; Same-Site=Lax; HttpOnly";
        return value;
    }
}

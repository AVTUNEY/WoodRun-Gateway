using System.Collections.Frozen;
using Microsoft.AspNetCore.Http;

namespace WoodRun.Proxy.Pipeline;

internal static class RequestHeaderCopier
{
    private static readonly FrozenSet<string> _replaced = new[]
    {
        "Host", "Expect", "Keep-Alive", "Proxy", "Proxy-Connection", "TE", "Upgrade", "Connection", "Via", "Transfer-Encoding",
        "X-Forwarded-For", "X-Forwarded-Proto", "X-Forwarded-Host", "X-Forwarded-Port", "X-Forwarded-Path", "X-Forwarded-Prefix", "X-Real-IP",
    }.ToFrozenSet(StringComparer.OrdinalIgnoreCase);

    public static void Copy(HttpContext context, ProxyExchange exchange, HttpRequestMessage proxyRequest)
    {
        var listed = UpstreamHeaders.ConnectionListed(context.Request, exchange);
        foreach (var (name, values) in context.Request.Headers)
        {
            if (_replaced.Contains(name) || (listed is not null && listed.Contains(name)))
            {
                continue;
            }

            Add(proxyRequest, name, values);
        }
    }

    private static void Add(HttpRequestMessage proxyRequest, string name, Microsoft.Extensions.Primitives.StringValues values)
    {
        if (IsContentHeader(name))
        {
            proxyRequest.Content?.Headers.TryAddWithoutValidation(name, (IEnumerable<string?>)values);
            return;
        }

        if (values.Count == 1)
        {
            proxyRequest.Headers.TryAddWithoutValidation(name, values[0]);
            return;
        }

        proxyRequest.Headers.TryAddWithoutValidation(name, (IEnumerable<string?>)values);
    }

    private static bool IsContentHeader(string name) =>
        name.StartsWith("Content-", StringComparison.OrdinalIgnoreCase)
        || name.Equals("Allow", StringComparison.OrdinalIgnoreCase)
        || name.Equals("Expires", StringComparison.OrdinalIgnoreCase)
        || name.Equals("Last-Modified", StringComparison.OrdinalIgnoreCase);
}

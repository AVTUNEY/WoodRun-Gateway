using System.Globalization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using WoodRun.Router.Snapshot;

namespace WoodRun.Proxy.Pipeline;

internal sealed record ForwardedValues(string Proto, string Host, string Port, string Path, string? Prefix)
{
    public static ForwardedValues Compute(HttpContext context, ProxyOptions options, RouteMatch match)
    {
        var request = context.Request;
        var host = NginxHost(request);
        var port = ServerPort(context, options).ToString(CultureInfo.InvariantCulture);
        var trusted = options.IsTrusted(ClientAddresses.Connection(context));
        var headers = request.Headers;
        var proto = trusted ? First(headers, "X-Forwarded-Proto") ?? request.Scheme : request.Scheme;
        var forwardedHost = trusted ? First(headers, "X-Forwarded-Host") ?? host : host;
        var forwardedPort = trusted ? First(headers, "X-Forwarded-Port") ?? port : port;
        var path = (trusted ? First(headers, "X-Forwarded-Path") : null) ?? PathOf(RawTarget(context));
        var prefix = (trusted ? First(headers, "X-Forwarded-Prefix") : null) ?? (match.Prefix != "/" ? match.Prefix : null);
        return new ForwardedValues(proto, forwardedHost, forwardedPort, path, prefix);
    }

    public static string RawTarget(HttpContext context) =>
        context.Features.Get<IHttpRequestFeature>()?.RawTarget ?? context.Request.Path.Value ?? "/";

    public static int ServerPort(HttpContext context, ProxyOptions options)
    {
        var local = context.Connection.LocalPort;
        return options.HostPorts.TryGetValue(local, out var mapped) ? mapped : local;
    }

    public static string NginxHost(HttpRequest request)
    {
        var value = request.Headers.Host.ToString();
        if (value.Length == 0)
        {
            return "";
        }

        if (value[0] == '[')
        {
            var closing = value.IndexOf(']', StringComparison.Ordinal);
            return (closing < 0 ? value : value[..(closing + 1)]).ToLowerInvariant();
        }

        var colon = value.IndexOf(':', StringComparison.Ordinal);
        return (colon < 0 ? value : value[..colon]).ToLowerInvariant();
    }

    private static string PathOf(string target)
    {
        var query = target.Length > 1 ? target.IndexOf('?', 1) : -1;
        return query < 0 ? target : target[..query];
    }

    private static string? First(IHeaderDictionary headers, string name) =>
        headers.TryGetValue(name, out var values) && values.Count > 0 ? values[0] : null;
}

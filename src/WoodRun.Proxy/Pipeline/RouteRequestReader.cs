using System.Net;
using Microsoft.AspNetCore.Connections.Features;
using Microsoft.AspNetCore.Http;
using WoodRun.Router.Atc.Semantics;
using WoodRun.Router.Snapshot;

namespace WoodRun.Proxy.Pipeline;

internal static class RouteRequestReader
{
    public static RouteRequest Read(HttpContext context, ProxyOptions options, IPAddress? clientIp, IReadOnlyList<string> fields)
    {
        var connection = context.Connection;
        return new RouteRequest
        {
            Method = context.Request.Method,
            Uri = ForwardedValues.RawTarget(context),
            Host = context.Request.Headers.Host.Count > 0 ? context.Request.Headers.Host[0] : null,
            Scheme = context.Request.Scheme,
            SourceIp = clientIp,
            SourcePort = connection.RemotePort,
            DestinationIp = Normalize(connection.LocalIpAddress),
            DestinationPort = ForwardedValues.ServerPort(context, options),
            Sni = context.Features.Get<ITlsHandshakeFeature>()?.HostName is { Length: > 0 } sni ? sni : null,
            Headers = Uses(fields, AtcFields.HeadersPrefix) ? Headers(context.Request.Headers) : null,
            Queries = Uses(fields, AtcFields.QueriesPrefix) ? QueryArguments.Parse(context.Request.QueryString.Value) : null,
        };
    }

    private static bool Uses(IReadOnlyList<string> fields, string prefix) =>
        fields.Any(field => field.StartsWith(prefix, StringComparison.Ordinal));

    private static IPAddress? Normalize(IPAddress? address) =>
        address is { IsIPv4MappedToIPv6: true } ? address.MapToIPv4() : address;

    private static Dictionary<string, IReadOnlyList<string>> Headers(IHeaderDictionary headers)
    {
        var result = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        foreach (var (name, values) in headers)
        {
            result[RouteRequest.HeaderKey(name)] = [.. values.OfType<string>()];
        }

        return result;
    }
}

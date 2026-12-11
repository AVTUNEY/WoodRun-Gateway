using System.Collections.Frozen;
using System.Globalization;
using Microsoft.AspNetCore.Http.Features;
using WoodRun.Core.Entities;
using WoodRun.Pdk.Context;

namespace WoodRun.Plugins.Ai.AiResponseTransformer;

internal static class AiResponseTransformerUpstream
{
    private const string HttpScheme = "http";
    private const string HttpsScheme = "https";
    private const string HostHeader = "Host";
    private const int HttpPort = 80;
    private const int HttpsPort = 443;

    private static readonly FrozenSet<string> _skippedHeaders = FrozenSet.Create(StringComparer.OrdinalIgnoreCase, HostHeader, "Transfer-Encoding", "Content-Length");

    public static HttpRequestMessage? Build(PluginContext context, byte[]? body)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (context.Service is not { } service)
        {
            return null;
        }

        var serviceRequest = context.ServiceRequest;
        var scheme = serviceRequest.Scheme ?? (service.Protocol is Protocol.Https or Protocol.Grpcs ? HttpsScheme : HttpScheme);
        var targetHost = serviceRequest.TargetHost;
        var host = targetHost ?? service.Host;
        var port = targetHost is null ? service.Port : serviceRequest.TargetPort;
        var request = new HttpRequestMessage(new HttpMethod(context.Request.Method), Url(context, scheme, host, port))
        {
            Content = new ByteArrayContent(body ?? []),
        };
        CopyHeaders(context, request);
        request.Headers.TryAddWithoutValidation(HostHeader, UpstreamHost(context, scheme, host, port));
        return request;
    }

    private static string Url(PluginContext context, string scheme, string host, int port)
    {
        var query = context.Request.RawQuery;
        var rawTarget = context.Http.Features.Get<IHttpRequestFeature>()?.RawTarget ?? "";
        var separator = query.Length > 0 || rawTarget.EndsWith('?') ? "?" : "";
        var authority = host.Contains(':', StringComparison.Ordinal) && !host.StartsWith('[') ? string.Concat("[", host, "]") : host;
        return string.Create(CultureInfo.InvariantCulture, $"{scheme}://{authority}:{port}{context.UpstreamUri ?? "/"}{separator}{query}");
    }

    private static string UpstreamHost(PluginContext context, string scheme, string host, int port)
    {
        if (context.ServiceRequest.UpstreamHost is { Length: > 0 } changed)
        {
            return changed;
        }

        if (context.Route is { PreserveHost: true } && context.Request.GetHeader(HostHeader) is { Length: > 0 } preserved)
        {
            return preserved;
        }

        var defaultPort = scheme == HttpsScheme ? HttpsPort : HttpPort;
        return port == defaultPort ? host : string.Create(CultureInfo.InvariantCulture, $"{host}:{port}");
    }

    private static void CopyHeaders(PluginContext context, HttpRequestMessage request)
    {
        foreach (var (name, values) in context.Http.Request.Headers)
        {
            if (_skippedHeaders.Contains(name) || name.StartsWith(':'))
            {
                continue;
            }

            foreach (var value in values)
            {
                if (!request.Headers.TryAddWithoutValidation(name, value))
                {
                    request.Content!.Headers.TryAddWithoutValidation(name, value);
                }
            }
        }
    }
}

using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Http;
using WoodRun.Pdk.Context;
using WoodRun.Proxy.Responses;

namespace WoodRun.Proxy.Pipeline;

internal static class GatewayResponses
{
    public static Task ErrorAsync(ProxyExchange exchange, int status, string? message, IReadOnlyList<KeyValuePair<string, string>>? headers = null)
    {
        MarkExited(exchange);
        var explicitType = ContentTypeOf(headers);
        if (explicitType is null && IsGrpcRequest(exchange.Context.Request))
        {
            var grpcStatus = GrpcStatuses.ForHttp(status);
            return ExitAsync(exchange, status, "", MimeTypes.Grpc, [.. headers ?? [], new(GrpcStatuses.StatusHeader, GrpcStatuses.Text(grpcStatus)), new(GrpcStatuses.MessageHeader, GrpcStatuses.Name(grpcStatus))]);
        }

        var contentType = explicitType ?? ResponseTypes.ForAccept(Accept(exchange.Context.Request));
        var body = ErrorTemplates.RenderFor(contentType, message ?? HttpErrorMessages.For(status), exchange.RequestId);
        return ExitAsync(exchange, status, body, contentType, WithoutContentType(headers));
    }

    public static Task FlushAsync(ProxyExchange exchange, PluginExit exit) => exit.Kind switch
    {
        PluginExitKind.Error => ErrorAsync(exchange, exit.Status, exit.Body, exit.Headers),
        PluginExitKind.Json => ExitAsync(exchange, exit.Status, exit.Body, ContentTypeOf(exit.Headers) is null ? MimeTypes.Json : null, exit.Headers),
        PluginExitKind.Cached => ExitAsync(exchange, exit.Status, exit.RawBody ?? [], exit.Headers, proxied: true),
        _ when exit.RawBody is { } raw => ExitAsync(exchange, exit.Status, raw, exit.Headers),
        _ when exit.Body is null && NginxErrorPages.Handles(exit.Status) => HandledErrorAsync(exchange, exit),
        _ => ExitAsync(exchange, exit.Status, exit.Body ?? "", null, exit.Headers),
    };

    private static Task HandledErrorAsync(ProxyExchange exchange, PluginExit exit)
    {
        if (exchange.Plugins is { } plugins)
        {
            plugins.Context.Unexpected = true;
        }

        return ErrorPageAsync(exchange, exit.Status, exit.Headers, proxied: false);
    }

    public static Task UpstreamFailureAsync(ProxyExchange exchange, int status) => ErrorPageAsync(exchange, status, null, proxied: true);

    private static Task ErrorPageAsync(ProxyExchange exchange, int status, IReadOnlyList<KeyValuePair<string, string>>? headers, bool proxied)
    {
        var request = exchange.Context.Request;
        var accept = Accept(request) ?? (request.ContentType is { Length: > 0 } type ? type : exchange.Options.ErrorDefaultType);
        if (accept.StartsWith(MimeTypes.Grpc, StringComparison.Ordinal))
        {
            return GrpcFailureAsync(exchange, status);
        }

        var contentType = ResponseTypes.ForAccept(accept);
        var body = ErrorTemplates.Render(contentType, HttpErrorMessages.For(status), exchange.RequestId);
        return ExitAsync(exchange, status, body, contentType, headers, proxied);
    }

    public static Task ExitAsync(ProxyExchange exchange, int status, string? body, string? contentType, IEnumerable<KeyValuePair<string, string>>? headers, bool proxied = false)
    {
        if (body is null && NginxPages.For(status) is { } page)
        {
            (body, contentType) = (page, NginxPages.ContentType);
        }

        return ExitAsync(exchange, status, body is null ? [] : Encoding.UTF8.GetBytes(body), headers, proxied, contentType);
    }

    private static async Task ExitAsync(ProxyExchange exchange, int status, ReadOnlyMemory<byte> bytes, IEnumerable<KeyValuePair<string, string>>? headers, bool proxied = false, string? contentType = null)
    {
        exchange.Timing?.BeginHeaders();
        var response = exchange.Context.Response;
        response.StatusCode = status;
        ExitHeaders.Apply(response.Headers, headers);
        if (contentType is not null)
        {
            response.ContentType = contentType;
        }

        response.ContentLength ??= bytes.Length;
        exchange.Plugins?.HeaderFilter();
        if (proxied)
        {
            ResponseHeaderFilter.AddProxiedHeaders(exchange);
        }
        else
        {
            AddExitHeaders(exchange);
        }

        exchange.Timing?.FinishHeaders(exchange);
        if (exchange.Plugins is { Context.HeaderFilterExited: true })
        {
            return;
        }

        NginxCharset.Apply(response, exchange.Options.Charset);
        bytes = FilterBody(exchange, bytes);
        if (bytes.Length > 0 && !HttpMethods.IsHead(exchange.Context.Request.Method))
        {
            await response.Body.WriteAsync(bytes, exchange.Context.RequestAborted);
        }
    }

    private static ReadOnlyMemory<byte> FilterBody(ProxyExchange exchange, ReadOnlyMemory<byte> bytes)
    {
        using (exchange.Timing?.Measure("body_filter"))
        {
            if (exchange.Plugins is not { HasBodyFilters: true })
            {
                return bytes;
            }
        }

        var response = exchange.Context.Response;
        var filtered = exchange.Plugins.FilterBody(bytes);
        response.ContentLength = response.ContentLength == filtered.Length ? filtered.Length : null;
        return filtered;
    }

    private static void MarkExited(ProxyExchange exchange)
    {
        if (exchange.Plugins is { } plugins)
        {
            plugins.Context.Exited = true;
        }
    }

    private static string? ContentTypeOf(IReadOnlyList<KeyValuePair<string, string>>? headers)
    {
        foreach (var (name, value) in headers ?? [])
        {
            if (string.Equals(name, ExitHeaders.ContentType, StringComparison.OrdinalIgnoreCase))
            {
                return value;
            }
        }

        return null;
    }

    private static KeyValuePair<string, string>[] WithoutContentType(IReadOnlyList<KeyValuePair<string, string>>? headers) =>
        headers is null ? [] : [.. headers.Where(static header => !string.Equals(header.Key, ExitHeaders.ContentType, StringComparison.OrdinalIgnoreCase))];

    private static Task GrpcFailureAsync(ProxyExchange exchange, int status)
    {
        var message = HttpErrorMessages.For(status);
        if (!IsGrpcRequest(exchange.Context.Request))
        {
            return ExitAsync(exchange, status, $"{{\"message\":\"{message}\"}}", MimeTypes.JsonPlain, null, proxied: true);
        }

        var grpcStatus = GrpcStatuses.Text(GrpcStatuses.ForHttp(status));
        return ExitAsync(exchange, status, "", null, [new(GrpcStatuses.StatusHeader, grpcStatus), new(GrpcStatuses.MessageHeader, message)], proxied: true);
    }

    private static bool IsGrpcRequest(HttpRequest request) =>
        request.ContentType?.StartsWith(MimeTypes.Grpc, StringComparison.Ordinal) == true && HttpProtocol.IsHttp2(request.Protocol);

    private static void AddExitHeaders(ProxyExchange exchange)
    {
        var options = exchange.Options;
        var headers = exchange.Context.Response.Headers;
        if (options.IsEnabled(ProxyHeaderNames.ResponseLatency))
        {
            var elapsed = ProxyExchange.Milliseconds(exchange.StartedAt, System.Diagnostics.Stopwatch.GetTimestamp());
            headers[ProxyHeaderNames.ResponseLatency] = elapsed.ToString(CultureInfo.InvariantCulture);
        }

        var viaIsOurs = options.IsEnabled(ProxyHeaderNames.Via) && headers.Via == options.ServerToken;
        if (!viaIsOurs)
        {
            if (options.IsEnabled(ProxyHeaderNames.Server))
            {
                headers.Server = options.ServerToken;
            }
            else
            {
                headers.Remove(ProxyHeaderNames.Server);
            }
        }

        if (options.IsEnabled(ProxyHeaderNames.RequestId))
        {
            headers[ProxyHeaderNames.RequestId] = exchange.RequestId;
        }
    }

    private static string? Accept(HttpRequest request) =>
        request.Headers.Accept.Count switch
        {
            0 => null,
            1 => request.Headers.Accept[0],
            _ => string.Join(',', request.Headers.Accept.OfType<string>()),
        };
}

using Microsoft.AspNetCore.Http;
using WoodRun.Core.Entities;

namespace WoodRun.Proxy.Pipeline;

internal static class ProtocolGate
{
    private const string Https = "https";
    private const string GrpcContentType = "application/grpc";

    public static Task? Check(ProxyExchange exchange)
    {
        var route = exchange.Match!.Route;
        var forwarded = exchange.Forwarded!;
        var protocols = route.Protocols;
        if (protocols.Contains(Protocol.Https) && !protocols.Contains(Protocol.Http) && forwarded.Proto != Https)
        {
            return HttpsRequired(exchange, route, forwarded);
        }

        return protocols.Contains(Protocol.Grpc) || protocols.Contains(Protocol.Grpcs) ? GrpcChecks(exchange, protocols, forwarded) : null;
    }

    private static Task? HttpsRequired(ProxyExchange exchange, Route route, ForwardedValues forwarded)
    {
        var status = route.HttpsRedirectStatusCode;
        if (status == StatusCodes.Status426UpgradeRequired)
        {
            return GatewayResponses.ErrorAsync(exchange, status, "Please use HTTPS protocol", [new("Connection", "Upgrade"), new("Upgrade", "TLS/1.2, HTTP/1.1")]);
        }

        if (status is 301 or 302 or 307 or 308)
        {
            var location = "https://" + forwarded.Host + ForwardedValues.RawTarget(exchange.Context);
            return GatewayResponses.ExitAsync(exchange, status, null, null, [new("Location", location)]);
        }

        return null;
    }

    private static Task? GrpcChecks(ProxyExchange exchange, IReadOnlyList<Protocol> protocols, ForwardedValues forwarded)
    {
        var request = exchange.Context.Request;
        if (request.ContentType is not { } contentType || !contentType.StartsWith(GrpcContentType, StringComparison.Ordinal))
        {
            return GatewayResponses.ErrorAsync(exchange, StatusCodes.Status415UnsupportedMediaType, "Non-gRPC request matched gRPC route");
        }

        if (!HttpProtocol.IsHttp2(request.Protocol))
        {
            return GatewayResponses.ErrorAsync(exchange, StatusCodes.Status426UpgradeRequired, "Please use HTTP2 protocol", [new("connection", "Upgrade"), new("upgrade", "HTTP/2")]);
        }

        if (!protocols.Contains(Protocol.Grpc) && forwarded.Proto != Https)
        {
            return GatewayResponses.ExitAsync(exchange, StatusCodes.Status200OK, null, null,
                [new("content-type", GrpcContentType), new("grpc-status", "1"), new("grpc-message", "gRPC request matched gRPCs route")]);
        }

        return null;
    }
}

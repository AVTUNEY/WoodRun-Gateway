using System.Net;
using System.Text.Json;
using WoodRun.Core;
using WoodRun.Core.Entities;
using WoodRun.Router.Snapshot;

namespace WoodRun.Router.Tests.Snapshot;

internal static class ScenarioJson
{
    public static RouterFlavor Flavor(JsonElement scenario) =>
        scenario.GetProperty("flavor").GetString() == "expressions" ? RouterFlavor.Expressions : RouterFlavor.TraditionalCompatible;

    public static RouteBinding Binding(JsonElement entry)
    {
        var route = entry.GetProperty("route");
        var fields = Transform.RouteJson.Parse(route);
        var service = entry.GetProperty("service");
        return new RouteBinding(new Route
        {
            Id = fields.Id,
            Protocols = [.. fields.Protocols.Select(ProtocolOf)],
            HttpsRedirectStatusCode = route.TryGetProperty("https_redirect_status_code", out var code) ? code.GetInt32() : 426,
            StripPath = route.GetProperty("strip_path").GetBoolean(),
            PreserveHost = route.GetProperty("preserve_host").GetBoolean(),
            RequestBuffering = true,
            ResponseBuffering = true,
            Snis = fields.Snis,
            Methods = fields.Methods,
            Hosts = fields.Hosts,
            Paths = fields.Paths,
            Headers = fields.Headers?.ToDictionary(static pair => pair.Key, static pair => pair.Value),
            RegexPriority = fields.RegexPriority,
            Expression = fields.Expression,
            Priority = fields.Priority,
        }, service.ValueKind == JsonValueKind.Null ? null : Service(service));
    }

    public static RouteRequest Request(JsonElement request) => new()
    {
        Method = request.GetProperty("method").GetString()!,
        Uri = request.GetProperty("uri").GetString()!,
        Host = request.GetProperty("host").GetString(),
        Scheme = request.GetProperty("scheme").GetString()!,
        SourceIp = IPAddress.Parse(request.GetProperty("src_ip").GetString()!),
        SourcePort = request.GetProperty("src_port").GetInt32(),
        DestinationIp = IPAddress.Parse(request.GetProperty("dst_ip").GetString()!),
        DestinationPort = request.GetProperty("dst_port").GetInt32(),
        Sni = request.GetProperty("sni").ValueKind == JsonValueKind.String ? request.GetProperty("sni").GetString() : null,
        Headers = Values(request.GetProperty("headers")),
        Queries = Values(request.GetProperty("queries")),
    };

    private static Service Service(JsonElement service) => new()
    {
        Id = service.GetProperty("id").GetString()!,
        Protocol = ProtocolOf(service.GetProperty("protocol").GetString()!),
        Host = service.GetProperty("host").GetString()!,
        Port = service.GetProperty("port").GetInt32(),
        Path = service.TryGetProperty("path", out var path) ? path.GetString() : null,
        Enabled = true,
    };

    private static Dictionary<string, IReadOnlyList<string>> Values(JsonElement values) =>
        values.ValueKind != JsonValueKind.Object
            ? []
            : values.EnumerateObject().ToDictionary(
                static property => property.Name,
                static property => (IReadOnlyList<string>)[.. property.Value.EnumerateArray().Select(static value => value.GetString()!)],
                StringComparer.Ordinal);

    private static Protocol ProtocolOf(string name) => name switch
    {
        "https" => Protocol.Https,
        "grpc" => Protocol.Grpc,
        "grpcs" => Protocol.Grpcs,
        "tcp" => Protocol.Tcp,
        "tls" => Protocol.Tls,
        "udp" => Protocol.Udp,
        "tls_passthrough" => Protocol.TlsPassthrough,
        _ => Protocol.Http,
    };
}

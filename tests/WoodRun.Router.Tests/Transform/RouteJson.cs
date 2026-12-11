using System.Text.Json;
using WoodRun.Core.Entities;
using WoodRun.Router.Transform;

namespace WoodRun.Router.Tests.Transform;

internal static class RouteJson
{
    public static RouteMatchFields Parse(JsonElement route) => new()
    {
        Id = route.GetProperty("id").GetString()!,
        Protocols = Strings(route, "protocols") ?? [],
        Snis = Strings(route, "snis"),
        Sources = Endpoints(route, "sources"),
        Destinations = Endpoints(route, "destinations"),
        Methods = Strings(route, "methods"),
        Hosts = Strings(route, "hosts"),
        Paths = Strings(route, "paths"),
        Headers = route.TryGetProperty("headers", out var headers)
            ? [.. headers.EnumerateObject().Select(static header => KeyValuePair.Create(header.Name, (IReadOnlyList<string>)[.. header.Value.EnumerateArray().Select(static value => value.GetString()!)]))]
            : null,
        Expression = route.TryGetProperty("expression", out var expression) ? expression.GetString() : null,
        Priority = route.TryGetProperty("priority", out var priority) ? priority.GetInt64() : null,
        RegexPriority = route.TryGetProperty("regex_priority", out var regexPriority) ? regexPriority.GetInt64() : null,
    };

    private static List<string>? Strings(JsonElement route, string name) =>
        route.TryGetProperty(name, out var values) ? [.. values.EnumerateArray().Select(static value => value.GetString()!)] : null;

    private static List<RouteEndpoint>? Endpoints(JsonElement route, string name) =>
        route.TryGetProperty(name, out var values)
            ? [.. values.EnumerateArray().Select(static value => new RouteEndpoint
            {
                Ip = value.TryGetProperty("ip", out var ip) ? ip.GetString() : null,
                Port = value.TryGetProperty("port", out var port) ? port.GetInt32() : null,
            })]
            : null;
}

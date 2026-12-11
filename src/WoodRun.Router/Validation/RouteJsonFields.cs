using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Core.Entities;
using WoodRun.Router.Transform;

namespace WoodRun.Router.Validation;

internal static class RouteJsonFields
{
    public static RouteMatchFields From(JsonObject route) => new()
    {
        Id = Text(route["id"]) ?? "",
        Protocols = Strings(route["protocols"]) ?? [],
        Snis = Strings(route["snis"]),
        Sources = Endpoints(route["sources"]),
        Destinations = Endpoints(route["destinations"]),
        Methods = Strings(route["methods"]),
        Hosts = Strings(route["hosts"]),
        Paths = Strings(route["paths"]),
        Headers = Headers(route["headers"]),
        Expression = Text(route["expression"]),
        Priority = Number(route["priority"]),
        RegexPriority = Number(route["regex_priority"]),
    };

    private static string? Text(JsonNode? node) =>
        node is JsonValue value && value.GetValueKind() == JsonValueKind.String ? value.GetValue<string>() : null;

    private static long? Number(JsonNode? node) =>
        node is JsonValue value && value.GetValueKind() == JsonValueKind.Number && value.TryGetValue<double>(out var number) ? (long)number : null;

    private static List<string>? Strings(JsonNode? node) =>
        node is JsonArray { Count: > 0 } array ? [.. array.Select(Text).OfType<string>()] : null;

    private static List<RouteEndpoint>? Endpoints(JsonNode? node) =>
        node is JsonArray { Count: > 0 } array
            ? [.. array.OfType<JsonObject>().Select(static endpoint => new RouteEndpoint
            {
                Ip = Text(endpoint["ip"]),
                Port = Number(endpoint["port"]) is { } port ? (int)port : null,
            })]
            : null;

    private static List<KeyValuePair<string, IReadOnlyList<string>>>? Headers(JsonNode? node) =>
        node is JsonObject { Count: > 0 } headers
            ? [.. headers.Select(static header => KeyValuePair.Create(header.Key, (IReadOnlyList<string>)(Strings(header.Value) ?? [])))]
            : null;
}

using System.Globalization;
using System.Net;
using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Traffic.Tests.ResponseRatelimiting;

internal sealed record ResponseRatelimitingResponse(HttpStatusCode Status, IReadOnlyDictionary<string, string> Headers, string Body)
{
    public double? Number(string header) =>
        Headers.TryGetValue(header, out var value) ? double.Parse(value, CultureInfo.InvariantCulture) : null;

    public double? UpstreamNumber(string header) =>
        JsonNode.Parse(Body)?["headers"]?[header]?.GetValue<string>() is { } value ? double.Parse(value, CultureInfo.InvariantCulture) : null;

    public string? Message => JsonNode.Parse(Body)?["message"]?.GetValue<string>();
}

using System.Net;
using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Auth.Tests.Support;

internal sealed record HmacResponse(HttpStatusCode Status, string? WwwAuthenticate, JsonNode? Json)
{
    public string? Message => Json?["message"]?.GetValue<string>();

    public string? UpstreamHeader(string name) => Json?["headers"]?[name]?.GetValue<string>();
}

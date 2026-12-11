using System.Net;
using System.Net.Http.Headers;
using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Observability.Tests.Support;

internal sealed record ZipkinProxyResponse(HttpStatusCode Status, JsonNode? Body, HttpResponseHeaders Headers)
{
    public string? UpstreamHeader(string name) => Body?["headers"]?[name]?.GetValue<string>();
}

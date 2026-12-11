using System.Net.Http.Headers;
using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Transform.Tests.Support;

internal sealed record GrpcResponse(int Status, string? Reason, HttpResponseHeaders Headers, HttpContentHeaders ContentHeaders, byte[] Body)
{
    public string Text => System.Text.Encoding.UTF8.GetString(Body);

    public JsonNode? Json => JsonNode.Parse(Body);

    public string? Header(string name) =>
        Headers.TryGetValues(name, out var values) || ContentHeaders.TryGetValues(name, out values) ? string.Join(", ", values) : null;
}

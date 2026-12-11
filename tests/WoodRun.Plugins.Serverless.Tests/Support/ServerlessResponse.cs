using System.Net;
using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Serverless.Tests.Support;

internal sealed record ServerlessResponse(HttpStatusCode Status, HttpResponseMessage Message, byte[] Bytes)
{
    public string Body => System.Text.Encoding.UTF8.GetString(Bytes);

    public JsonNode Json => JsonNode.Parse(Body) ?? throw new InvalidOperationException("null body");

    public string? Header(string name) =>
        Message.Headers.TryGetValues(name, out var values) || Message.Content.Headers.TryGetValues(name, out values) ? string.Join(", ", values) : null;

    public IReadOnlyList<string> HeaderValues(string name) =>
        Message.Headers.NonValidated.TryGetValues(name, out var values) || Message.Content.Headers.NonValidated.TryGetValues(name, out values) ? [.. values] : [];

    public long? ContentLength => Message.Content.Headers.ContentLength;
}

using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Ai.Tests.Support;

internal sealed record RecordedRequest(string Path, string Query, IReadOnlyDictionary<string, string> Headers, string Body)
{
    public JsonObject? Json => JsonNode.Parse(Body) as JsonObject;
}

using System.Text.Json.Nodes;

namespace WoodRun.Pdk.Requests;

public sealed record RequestBody(JsonNode? Value, string? Error, string? MimeType)
{
    public JsonObject? AsObject => Value as JsonObject;
}

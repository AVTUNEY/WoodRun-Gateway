using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Traffic.Tests.Acme;

internal sealed record AcmeFakeReply(int Status, string ContentType, string Body, IReadOnlyList<KeyValuePair<string, string>> Headers)
{
    public static AcmeFakeReply Json(int status, JsonNode body, params KeyValuePair<string, string>[] headers) =>
        new(status, "application/json", body.ToJsonString(), headers);

    public static AcmeFakeReply Problem(string type, string detail, int status = 400) =>
        new(status, "application/problem+json", new JsonObject { ["type"] = type, ["detail"] = detail, ["status"] = status }.ToJsonString(), []);
}

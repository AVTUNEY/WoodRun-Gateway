using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Traffic.Acme;

internal sealed record AcmePosted(JsonNode? Json, string Text, AcmeHttpReply? Reply, string? Error)
{
    public static AcmePosted Failed(string? error) => new(null, "", null, error);

    public string? Field(string name) => AcmeJson.Text(Json, name);

    public string? Header(string name) => Reply?.Header(name);
}

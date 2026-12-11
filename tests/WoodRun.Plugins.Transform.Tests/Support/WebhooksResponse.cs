using System.Net;
using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Transform.Tests.Support;

internal sealed record WebhooksResponse(HttpStatusCode Status, string Body)
{
    public const string BadRequestMessage = "Bad request";

    public string? Message => JsonNode.Parse(Body)?["message"]?.GetValue<string>();

    public void AssertBadRequest()
    {
        Assert.Equal(HttpStatusCode.BadRequest, Status);
        Assert.Equal(BadRequestMessage, Message);
    }
}

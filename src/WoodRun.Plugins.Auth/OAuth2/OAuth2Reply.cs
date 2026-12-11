using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Auth.OAuth2;

internal sealed class OAuth2Reply
{
    public JsonObject Body { get; set; } = [];

    public bool IsUnauthorizedClient { get; set; }

    public bool IsError => OAuth2Errors.IsError(Body);

    public void Fail(string error, string description) => Body = OAuth2Errors.Create(error, description);
}

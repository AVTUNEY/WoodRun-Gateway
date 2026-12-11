using System.Net;
using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Auth.Tests.LdapAuth;

internal sealed record LdapProxyResponse(HttpStatusCode Status, string? WwwAuthenticate, JsonNode? Json)
{
    public string? Message => Json?["message"]?.GetValue<string>();

    public string? RequestHeader(string name) => Json?["headers"]?[name]?.GetValue<string>();
}

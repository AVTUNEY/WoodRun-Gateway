using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Auth.Jwt;

internal sealed record JwtFailure(JsonObject Body, string? WwwAuthenticate)
{
    public static JwtFailure Message(string message, string? wwwAuthenticate) =>
        new(new JsonObject { ["message"] = message }, wwwAuthenticate);
}

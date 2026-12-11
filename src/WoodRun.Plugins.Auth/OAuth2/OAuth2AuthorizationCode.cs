using System.Text.Json;

namespace WoodRun.Plugins.Auth.OAuth2;

internal sealed record OAuth2AuthorizationCode(string Id, bool HasService, string? ServiceId, string? CredentialId, string? Code, string? AuthenticatedUserId, string? Scope, string? Challenge, string? ChallengeMethod, string? PluginId, double? Ttl)
{
    public static OAuth2AuthorizationCode? From(JsonElement json) => OAuth2Json.Text(json, "id") is { } id
        ? new OAuth2AuthorizationCode(
            id,
            OAuth2Json.HasForeign(json, "service"),
            OAuth2Json.ForeignId(json, "service"),
            OAuth2Json.ForeignId(json, "credential"),
            OAuth2Json.Text(json, OAuth2AuthorizationCodesSchema.CodeField),
            OAuth2Json.Text(json, "authenticated_userid"),
            OAuth2Json.Text(json, "scope"),
            OAuth2Json.Text(json, "challenge"),
            OAuth2Json.Text(json, "challenge_method"),
            OAuth2Json.ForeignId(json, "plugin"),
            OAuth2Json.Number(json, "ttl"))
        : null;
}

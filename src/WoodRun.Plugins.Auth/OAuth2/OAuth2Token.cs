using System.Text.Json;

namespace WoodRun.Plugins.Auth.OAuth2;

internal sealed record OAuth2Token(string Id, bool HasService, string? ServiceId, string? CredentialId, double ExpiresIn, double CreatedAt, string? AccessToken, string? RefreshToken, string? AuthenticatedUserId, string? Scope, double? Ttl)
{
    public static OAuth2Token? From(JsonElement json) => OAuth2Json.Text(json, "id") is { } id
        ? new OAuth2Token(
            id,
            OAuth2Json.HasForeign(json, "service"),
            OAuth2Json.ForeignId(json, "service"),
            OAuth2Json.ForeignId(json, "credential"),
            OAuth2Json.Number(json, "expires_in") ?? 0,
            OAuth2Json.Number(json, "created_at") ?? 0,
            OAuth2Json.Text(json, OAuth2TokensSchema.AccessTokenField),
            OAuth2Json.Text(json, OAuth2TokensSchema.RefreshTokenField),
            OAuth2Json.Text(json, "authenticated_userid"),
            OAuth2Json.Text(json, "scope"),
            OAuth2Json.Number(json, "ttl"))
        : null;
}

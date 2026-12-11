using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Auth.OAuth2;

internal sealed class OAuth2TokenIssuer(OAuth2Config config, TimeProvider time)
{
    private const string Bearer = "bearer";

    public async Task<JsonObject> IssueAsync(OAuth2Store store, string? serviceId, OAuth2Client client, JsonNode? authenticatedUserId, string? scope, bool disableRefresh, OAuth2Token? existing = null)
    {
        var expiration = config.TokenExpiration;
        double? ttl = expiration > 0 && config.RefreshTokenTtl > 0 ? config.RefreshTokenTtl : null;
        string? refreshToken;
        JsonObject token;
        if (existing is not null && config.ReuseRefreshToken)
        {
            var changes = new JsonObject
            {
                ["access_token"] = OAuth2RandomString.Next(),
                ["expires_in"] = Number(expiration),
                ["created_at"] = Math.Floor(time.GetUtcNow().ToUnixTimeMilliseconds() / 1000.0),
            };
            token = await store.UpdateAsync(OAuth2TokensSchema.Name, existing.Id, changes, ttl);
            refreshToken = token["refresh_token"]?.GetValue<string>();
        }
        else
        {
            refreshToken = !disableRefresh && expiration > 0 ? OAuth2RandomString.Next() : null;
            token = await store.InsertAsync(OAuth2TokensSchema.Name, NewToken(serviceId, client, authenticatedUserId, scope, expiration, refreshToken), ttl);
        }

        var response = new JsonObject { ["access_token"] = token["access_token"]?.DeepClone(), ["token_type"] = Bearer };
        if (expiration > 0)
        {
            response["expires_in"] = token["expires_in"]?.DeepClone();
        }

        if (refreshToken is not null)
        {
            response["refresh_token"] = refreshToken;
        }

        return response;
    }

    private static JsonObject NewToken(string? serviceId, OAuth2Client client, JsonNode? authenticatedUserId, string? scope, double expiration, string? refreshToken)
    {
        var token = new JsonObject { ["credential"] = new JsonObject { ["id"] = client.Id }, ["expires_in"] = Number(expiration) };
        if (serviceId is not null)
        {
            token["service"] = new JsonObject { ["id"] = serviceId };
        }

        if (authenticatedUserId is not null)
        {
            token["authenticated_userid"] = authenticatedUserId.DeepClone();
        }

        if (refreshToken is not null)
        {
            token["refresh_token"] = refreshToken;
        }

        if (scope is not null)
        {
            token["scope"] = scope;
        }

        return token;
    }

    private static JsonValue Number(double value) =>
        value == Math.Floor(value) && Math.Abs(value) < long.MaxValue ? JsonValue.Create((long)value) : JsonValue.Create(value);
}

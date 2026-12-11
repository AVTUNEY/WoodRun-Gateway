using System.Text.Json.Nodes;
using WoodRun.Core.Storage;

namespace WoodRun.Plugins.Auth.OAuth2;

internal sealed class OAuth2Store(OAuth2Index index, IEntityStorage? storage, TimeProvider time)
{
    private const string IdField = "id";

    public bool HasDatabase => storage is not null;

    public ValueTask<OAuth2Client?> ClientByClientIdAsync(string clientId) =>
        index.ClientsByClientId.TryGetValue(clientId, out var client) || storage is null
            ? ValueTask.FromResult(client)
            : SelectClientAsync(OAuth2CredentialsSchema.ClientIdField, clientId);

    public ValueTask<OAuth2Client?> ClientByIdAsync(string id) =>
        index.ClientsById.TryGetValue(id, out var client) || storage is null
            ? ValueTask.FromResult(client)
            : SelectClientAsync(IdField, id);

    public ValueTask<OAuth2Token?> TokenByAccessTokenAsync(string accessToken)
    {
        if (storage is null)
        {
            return ValueTask.FromResult(index.TokensByAccessToken.TryGetValue(accessToken, out var token) && IsLive(token.Ttl) ? token : null);
        }

        return SelectTokenAsync(OAuth2TokensSchema.AccessTokenField, accessToken, throwOnError: true);
    }

    public ValueTask<OAuth2Token?> TokenByRefreshTokenAsync(string refreshToken)
    {
        if (storage is null)
        {
            return ValueTask.FromResult(index.TokensByRefreshToken.TryGetValue(refreshToken, out var token) && IsLive(token.Ttl) ? token : null);
        }

        return SelectTokenAsync(OAuth2TokensSchema.RefreshTokenField, refreshToken, throwOnError: false);
    }

    public async ValueTask<OAuth2AuthorizationCode?> CodeAsync(string code)
    {
        if (storage is null)
        {
            return index.Codes.TryGetValue(code, out var found) && IsLive(found.Ttl) ? found : null;
        }

        var result = await storage.SelectByFieldAsync(OAuth2AuthorizationCodesSchema.Name, OAuth2AuthorizationCodesSchema.CodeField, code, CancellationToken.None);
        return result.Entity is { } entity ? OAuth2AuthorizationCode.From(OAuth2Json.Element(entity)) : null;
    }

    public async Task<JsonObject> InsertAsync(string entity, JsonObject values, double? ttl)
    {
        var result = storage is null
            ? EntityStorageResult.Failed($"cannot create '{entity}' entities when not using a database")
            : await storage.InsertAsync(entity, values, ttl, CancellationToken.None);
        return Written(result);
    }

    public async Task<JsonObject> UpdateAsync(string entity, string id, JsonObject values, double? ttl)
    {
        var result = storage is null
            ? EntityStorageResult.Failed($"cannot update '{entity}' entities when not using a database")
            : await storage.UpdateAsync(entity, id, values, ttl, CancellationToken.None);
        return Written(result);
    }

    public async Task<string?> TryUpdateAsync(string entity, string id, JsonObject values)
    {
        var result = storage is null
            ? EntityStorageResult.Failed($"cannot update '{entity}' entities when not using a database")
            : await storage.UpdateAsync(entity, id, values, null, CancellationToken.None);
        return result.Error;
    }

    public async Task DeleteAsync(string entity, string id)
    {
        if (storage is not null)
        {
            await storage.DeleteAsync(entity, id, CancellationToken.None);
        }
    }

    private async ValueTask<OAuth2Client?> SelectClientAsync(string field, string value)
    {
        var result = field == IdField
            ? await storage!.SelectAsync(OAuth2CredentialsSchema.Name, value, CancellationToken.None)
            : await storage!.SelectByFieldAsync(OAuth2CredentialsSchema.Name, field, value, CancellationToken.None);
        if (result.Error is { } error)
        {
            throw new InvalidOperationException(error);
        }

        return result.Entity is { } entity ? OAuth2Client.From(OAuth2Json.Element(entity)) : null;
    }

    private async ValueTask<OAuth2Token?> SelectTokenAsync(string field, string value, bool throwOnError)
    {
        var result = await storage!.SelectByFieldAsync(OAuth2TokensSchema.Name, field, value, CancellationToken.None);
        if (result.Error is { } error && throwOnError)
        {
            throw new InvalidOperationException(error);
        }

        return result.Entity is { } entity ? OAuth2Token.From(OAuth2Json.Element(entity)) : null;
    }

    private bool IsLive(double? ttl) => ttl is not { } expiresAt || expiresAt - time.GetUtcNow().ToUnixTimeSeconds() > 0;

    private static JsonObject Written(EntityStorageResult result) =>
        result.Entity ?? throw new InvalidOperationException(result.Error ?? "the database returned no entity");
}

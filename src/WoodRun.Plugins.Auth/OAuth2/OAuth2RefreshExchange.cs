using WoodRun.Pdk.Context;

namespace WoodRun.Plugins.Auth.OAuth2;

internal sealed class OAuth2RefreshExchange(OAuth2Config config, OAuth2TokenIssuer issuer)
{
    private const string RefreshTokenParameter = "refresh_token";

    public async Task ExchangeAsync(PluginContext context, OAuth2Store store, OAuth2GrantRequest request, OAuth2Reply reply)
    {
        var serviceId = OAuth2Services.CurrentServiceId(context, config);
        var parameters = request.Parameters;
        var token = parameters.IsTruthy(RefreshTokenParameter) && parameters.Text(RefreshTokenParameter) is { } text ? await store.TokenByRefreshTokenAsync(text) : null;
        if (token is null || !ServiceMatches(token, serviceId))
        {
            reply.Fail(OAuth2Errors.InvalidRequest, OAuth2Errors.InvalidRefreshToken);
            return;
        }

        if (token.CredentialId != request.Client!.Id)
        {
            reply.Fail(OAuth2Errors.InvalidClient, OAuth2Errors.InvalidClientAuthentication);
            return;
        }

        if (!OAuth2Scopes.AreAllowed(token.Scope, config.Scopes))
        {
            reply.Fail(OAuth2Errors.InvalidScope, "Scope mismatch");
            return;
        }

        reply.Body = await issuer.IssueAsync(store, OAuth2Services.TokenServiceId(context, config), request.Client, OAuth2Nodes.Text(token.AuthenticatedUserId), token.Scope, disableRefresh: false, token);
        if (!config.ReuseRefreshToken)
        {
            await store.DeleteAsync(OAuth2TokensSchema.Name, token.Id);
        }
    }

    private static bool ServiceMatches(OAuth2Token token, string? serviceId)
    {
        if (serviceId is null)
        {
            return true;
        }

        if (!token.HasService)
        {
            throw new InvalidOperationException("attempt to index field 'service' (a nil value)");
        }

        return serviceId == token.ServiceId;
    }
}

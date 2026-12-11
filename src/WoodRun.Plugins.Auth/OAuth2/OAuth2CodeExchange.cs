using WoodRun.Pdk.Context;

namespace WoodRun.Plugins.Auth.OAuth2;

internal sealed class OAuth2CodeExchange(OAuth2Config config, OAuth2TokenIssuer issuer, string pluginId)
{
    private const string CodeParameter = "code";

    public async Task ExchangeAsync(PluginContext context, OAuth2Store store, OAuth2GrantRequest request, OAuth2Reply reply)
    {
        var serviceId = OAuth2Services.CurrentServiceId(context, config);
        var code = request.Parameters.IsTruthy(CodeParameter) && request.Parameters.Text(CodeParameter) is { } text ? await store.CodeAsync(text) : null;
        var client = request.Client!;
        if (!Matches(code, serviceId, client))
        {
            reply.Fail(OAuth2Errors.InvalidRequest, OAuth2Errors.InvalidCode);
        }

        if (!reply.IsError && code is not null && OAuth2Pkce.IsRequired(config, client, code.ChallengeMethod is not null) && OAuth2Pkce.ValidateVerifier(request.Parameters, code) is { } pkceError)
        {
            reply.Body = pkceError;
        }

        if (!reply.IsError && config.GlobalCredentials && code!.PluginId is { } codePluginId && codePluginId != pluginId)
        {
            reply.Fail(OAuth2Errors.InvalidRequest, OAuth2Errors.InvalidCode);
        }

        if (reply.IsError)
        {
            return;
        }

        reply.Body = await issuer.IssueAsync(store, OAuth2Services.TokenServiceId(context, config), client, OAuth2Nodes.Text(code!.AuthenticatedUserId), code.Scope, disableRefresh: false);
        await store.DeleteAsync(OAuth2AuthorizationCodesSchema.Name, code.Id);
    }

    private static bool Matches(OAuth2AuthorizationCode? code, string? serviceId, OAuth2Client client)
    {
        if (code is null)
        {
            return false;
        }

        if (serviceId is not null && !code.HasService)
        {
            throw new InvalidOperationException("attempt to index field 'service' (a nil value)");
        }

        return (serviceId is null || serviceId == code.ServiceId) && code.CredentialId == client.Id;
    }
}

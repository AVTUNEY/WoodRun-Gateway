using System.Text.Json.Nodes;
using WoodRun.Pdk.Context;

namespace WoodRun.Plugins.Auth.OAuth2;

internal sealed class OAuth2Grants(OAuth2Config config, OAuth2TokenIssuer issuer, OAuth2CodeExchange codes, OAuth2RefreshExchange refreshes)
{
    private const string AuthenticatedUserIdParameter = "authenticated_userid";
    private const string ProvisionKeyParameter = "provision_key";

    public Task RunAsync(PluginContext context, OAuth2Store store, OAuth2GrantRequest request, OAuth2Reply reply) => request.GrantType switch
    {
        OAuth2TokenEndpoint.AuthorizationCode => codes.ExchangeAsync(context, store, request, reply),
        OAuth2TokenEndpoint.ClientCredentials => ClientCredentialsAsync(context, store, request, reply),
        OAuth2TokenEndpoint.Password => PasswordAsync(context, store, request, reply),
        OAuth2TokenEndpoint.RefreshToken => refreshes.ExchangeAsync(context, store, request, reply),
        _ => Task.CompletedTask,
    };

    private async Task ClientCredentialsAsync(PluginContext context, OAuth2Store store, OAuth2GrantRequest request, OAuth2Reply reply)
    {
        var parameters = request.Parameters;
        if (parameters.IsTruthy(AuthenticatedUserIdParameter) && config.ProvisionKey != parameters.Text(ProvisionKeyParameter))
        {
            reply.Fail(OAuth2Errors.InvalidProvisionKey, OAuth2Errors.InvalidProvisionKeyDescription);
            return;
        }

        if (request.Client is not { } client)
        {
            reply.Fail(OAuth2Errors.InvalidClient, OAuth2Errors.InvalidClientAuthentication);
            return;
        }

        await IssueAsync(context, store, client, parameters, reply, disableRefresh: true);
    }

    private async Task PasswordAsync(PluginContext context, OAuth2Store store, OAuth2GrantRequest request, OAuth2Reply reply)
    {
        var parameters = request.Parameters;
        if (config.ProvisionKey != parameters.Text(ProvisionKeyParameter))
        {
            reply.Fail(OAuth2Errors.InvalidProvisionKey, OAuth2Errors.InvalidProvisionKeyDescription);
            return;
        }

        if (parameters.IsBlank(AuthenticatedUserIdParameter))
        {
            reply.Fail(OAuth2Errors.InvalidAuthenticatedUserId, OAuth2Errors.MissingAuthenticatedUserId);
            return;
        }

        await IssueAsync(context, store, request.Client!, parameters, reply, disableRefresh: false);
    }

    private async Task IssueAsync(PluginContext context, OAuth2Store store, OAuth2Client client, OAuth2Parameters parameters, OAuth2Reply reply, bool disableRefresh)
    {
        var (scope, error) = OAuth2Scopes.Retrieve(parameters, config);
        if (error is not null)
        {
            reply.Body = error;
            return;
        }

        reply.Body = await issuer.IssueAsync(store, OAuth2Services.TokenServiceId(context, config), client, parameters.Node(AuthenticatedUserIdParameter), scope, disableRefresh);
    }
}

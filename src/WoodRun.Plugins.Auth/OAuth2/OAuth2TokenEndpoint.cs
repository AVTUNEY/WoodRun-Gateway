using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using WoodRun.Pdk.Context;

namespace WoodRun.Plugins.Auth.OAuth2;

internal sealed class OAuth2TokenEndpoint(OAuth2Config config, OAuth2Https https, OAuth2Grants grants, ILogger logger)
{
    public const string AuthorizationCode = "authorization_code";
    public const string ClientCredentials = "client_credentials";
    public const string RefreshToken = "refresh_token";
    public const string Password = "password";

    private const string GrantTypeParameter = "grant_type";
    private const string RedirectUriParameter = "redirect_uri";
    private const string BasicChallenge = "Basic realm=\"OAuth2.0\"";
    private const int Unauthorized = 401;
    private const int BadRequest = 400;
    private const int Ok = 200;

    public async ValueTask IssueAsync(PluginContext context, OAuth2Store store)
    {
        var parameters = await OAuth2Parameters.ReadAsync(context);
        var reply = new OAuth2Reply();
        var (isHttps, httpsError) = https.Check(context);
        if (!isHttps)
        {
            reply.Fail(OAuth2Errors.AccessDenied, httpsError ?? OAuth2Errors.MustUseHttps);
        }
        else
        {
            await HandleAsync(context, parameters, store, reply);
        }

        parameters.CopyTo(reply.Body, "state");
        var status = reply.IsError ? (reply.IsUnauthorizedClient ? Unauthorized : BadRequest) : Ok;
        List<KeyValuePair<string, string>> headers = [.. OAuth2Exit.NoStoreHeaders];
        if (reply.IsUnauthorizedClient)
        {
            headers.Add(new("www-authenticate", BasicChallenge));
        }

        context.Response.ExitJson(status, reply.Body, headers);
    }

    private async Task HandleAsync(PluginContext context, OAuth2Parameters parameters, OAuth2Store store, OAuth2Reply reply)
    {
        var grantType = parameters.Text(GrantTypeParameter);
        if (!IsSupported(grantType))
        {
            reply.Fail(OAuth2Errors.UnsupportedGrantType, "Invalid grant_type");
        }

        var credentials = OAuth2ClientCredentials.Retrieve(context, parameters, config);
        var client = await OAuth2Clients.FindAsync(store, credentials.ClientId);
        if (grantType != ClientCredentials)
        {
            CheckRedirectUri(parameters, client, credentials, reply);
        }

        if (client is not null)
        {
            await AuthenticateClientAsync(store, client, credentials, reply);
        }

        if (!reply.IsError)
        {
            await grants.RunAsync(context, store, new OAuth2GrantRequest(grantType, parameters, client), reply);
        }
    }

    private bool IsSupported(string? grantType) =>
        grantType is AuthorizationCode or RefreshToken
        || (config.EnableClientCredentials && grantType == ClientCredentials)
        || (config.EnablePasswordGrant && grantType == Password);

    private static void CheckRedirectUri(OAuth2Parameters parameters, OAuth2Client? client, OAuth2ClientCredentials credentials, OAuth2Reply reply)
    {
        if (client?.RedirectUris is not { } allowed)
        {
            reply.Fail(OAuth2Errors.InvalidClient, OAuth2Errors.InvalidClientAuthentication);
            reply.IsUnauthorizedClient |= credentials.FromAuthorizationHeader;
            return;
        }

        var redirectUri = parameters.IsTruthy(RedirectUriParameter) ? parameters.Text(RedirectUriParameter) : (allowed.Count > 0 ? allowed[0] : null);
        if (!OAuth2LuaText.Contains(allowed, redirectUri))
        {
            reply.Fail(OAuth2Errors.InvalidRequest, OAuth2Errors.RedirectUriMismatch);
        }
    }

    private async Task AuthenticateClientAsync(OAuth2Store store, OAuth2Client client, OAuth2ClientCredentials credentials, OAuth2Reply reply)
    {
        if (client.IsConfidential)
        {
            if (!await IsAuthenticatedAsync(store, client, credentials.ClientSecret))
            {
                reply.Fail(OAuth2Errors.InvalidClient, OAuth2Errors.InvalidClientAuthentication);
                reply.IsUnauthorizedClient |= credentials.FromAuthorizationHeader;
            }

            return;
        }

        if (client.IsPublic && credentials.HasSecret)
        {
            reply.Fail(OAuth2Errors.InvalidRequest, "client_secret is disallowed for public clients");
        }
    }

    private async Task<bool> IsAuthenticatedAsync(OAuth2Store store, OAuth2Client client, string? secret)
    {
        if (!client.HashSecret)
        {
            return client.ClientSecret == secret;
        }

        var authenticated = OAuth2Secret.Verify(secret, client.ClientSecret);
        if (authenticated && OAuth2Secret.NeedsRehash(client.ClientSecret))
        {
            var changes = new JsonObject { [OAuth2CredentialsSchema.ClientSecretField] = secret, [OAuth2CredentialsSchema.HashSecretField] = true };
            if (await store.TryUpdateAsync(OAuth2CredentialsSchema.Name, client.Id, changes) is { } error)
            {
                OAuth2Log.RehashFailed(logger, error);
            }
        }

        return authenticated;
    }
}

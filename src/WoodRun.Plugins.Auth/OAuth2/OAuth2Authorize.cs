using System.Text.Json.Nodes;
using WoodRun.Core.Tools;
using WoodRun.Pdk.Context;

namespace WoodRun.Plugins.Auth.OAuth2;

internal sealed class OAuth2Authorize(OAuth2Config config, OAuth2Https https, OAuth2TokenIssuer issuer, string pluginId)
{
    private const string Code = "code";
    private const string Token = "token";
    private const string ResponseTypeParameter = "response_type";
    private const string ClientIdParameter = "client_id";
    private const string RedirectUriParameter = "redirect_uri";
    private const string AuthenticatedUserIdParameter = "authenticated_userid";
    private const string ProvisionKeyParameter = "provision_key";
    private const double CodeTtl = 300;
    private const int BadRequest = 400;
    private const int Ok = 200;

    public async ValueTask AuthorizeAsync(PluginContext context, OAuth2Store store)
    {
        var request = new OAuth2AuthorizeRequest(await OAuth2Parameters.ReadAsync(context));
        var reply = request.Reply;
        var (isHttps, httpsError) = https.Check(context);
        if (!isHttps)
        {
            reply.Fail(OAuth2Errors.AccessDenied, httpsError ?? OAuth2Errors.MustUseHttps);
        }
        else if (config.ProvisionKey != request.Parameters.Text(ProvisionKeyParameter))
        {
            reply.Fail(OAuth2Errors.InvalidProvisionKey, OAuth2Errors.InvalidProvisionKeyDescription);
        }
        else if (request.Parameters.IsBlank(AuthenticatedUserIdParameter))
        {
            reply.Fail(OAuth2Errors.InvalidAuthenticatedUserId, OAuth2Errors.MissingAuthenticatedUserId);
        }
        else
        {
            await ProcessAsync(context, store, request);
        }

        request.Parameters.CopyTo(reply.Body, "state");
        Respond(context, request);
    }

    private async Task ProcessAsync(PluginContext context, OAuth2Store store, OAuth2AuthorizeRequest request)
    {
        var parameters = request.Parameters;
        var reply = request.Reply;
        var responseType = parameters.Text(ResponseTypeParameter);
        if (!((responseType == Code && config.EnableAuthorizationCode) || (config.EnableImplicitGrant && responseType == Token)))
        {
            reply.Fail(OAuth2Errors.UnsupportedResponseType, "Invalid response_type");
        }

        var (scope, scopeError) = OAuth2Scopes.Retrieve(parameters, config);
        if (scopeError is not null)
        {
            reply.Body = scopeError;
        }

        await ResolveRedirectAsync(store, request);
        CheckChallenge(request, out var challenge, out var challengeMethod);
        if (reply.IsError)
        {
            return;
        }

        if (responseType == Code)
        {
            reply.Body = await InsertCodeAsync(context, store, request, scope, challenge, challengeMethod);
            return;
        }

        reply.Body = await issuer.IssueAsync(store, OAuth2Services.TokenServiceId(context, config), request.Client!, parameters.Node(AuthenticatedUserIdParameter), scope, disableRefresh: true);
        request.IsImplicitGrant = true;
    }

    private static async Task ResolveRedirectAsync(OAuth2Store store, OAuth2AuthorizeRequest request)
    {
        var parameters = request.Parameters;
        request.Client = await OAuth2Clients.FindAsync(store, parameters.Text(ClientIdParameter));
        if (request.Client?.RedirectUris is not { } allowed)
        {
            request.Reply.Fail(OAuth2Errors.InvalidClient, OAuth2Errors.InvalidClientAuthentication);
        }
        else
        {
            var first = allowed.Count > 0 ? allowed[0] : null;
            request.RedirectUri = parameters.IsTruthy(RedirectUriParameter) ? parameters.Text(RedirectUriParameter) : first;
            if (!OAuth2LuaText.Contains(allowed, request.RedirectUri))
            {
                request.Reply.Fail(OAuth2Errors.InvalidRequest, OAuth2Errors.RedirectUriMismatch);
                request.RedirectUri = first;
            }
        }

        request.ParsedRedirectUri = request.RedirectUri is { Length: > 0 } uri ? SocketUrl.Parse(uri) : null;
    }

    private void CheckChallenge(OAuth2AuthorizeRequest request, out string? challenge, out string? challengeMethod)
    {
        var (found, error, method) = OAuth2Pkce.RetrieveChallenge(request.Parameters);
        challenge = found;
        challengeMethod = found is null ? null : method;
        if (error is not null)
        {
            request.Reply.Fail(OAuth2Errors.InvalidRequest, error);
        }
        else if (request.Client is { } client && found is null && OAuth2Pkce.IsRequired(config, client))
        {
            request.Reply.Fail(OAuth2Errors.InvalidRequest, "code_challenge is required for " + client.ClientType + " clients");
        }
    }

    private async Task<JsonObject> InsertCodeAsync(PluginContext context, OAuth2Store store, OAuth2AuthorizeRequest request, string? scope, string? challenge, string? challengeMethod)
    {
        var values = new JsonObject { ["credential"] = new JsonObject { ["id"] = request.Client!.Id }, ["plugin"] = new JsonObject { ["id"] = pluginId } };
        if (OAuth2Services.CurrentServiceId(context, config) is { } serviceId)
        {
            values["service"] = new JsonObject { ["id"] = serviceId };
        }

        request.Parameters.CopyTo(values, AuthenticatedUserIdParameter);
        AddIfPresent(values, "scope", scope);
        AddIfPresent(values, "challenge", challenge);
        AddIfPresent(values, "challenge_method", challengeMethod);
        var code = await store.InsertAsync(OAuth2AuthorizationCodesSchema.Name, values, CodeTtl);
        return new JsonObject { [Code] = code[OAuth2AuthorizationCodesSchema.CodeField]?.DeepClone() };
    }

    private static void AddIfPresent(JsonObject values, string name, string? value)
    {
        if (value is not null)
        {
            values[name] = value;
        }
    }

    private static void Respond(PluginContext context, OAuth2AuthorizeRequest request)
    {
        var reply = request.Reply;
        var status = reply.IsError ? BadRequest : Ok;
        var body = request.ParsedRedirectUri is { } parsed
            ? new JsonObject { ["redirect_uri"] = OAuth2RedirectUri.Build(parsed, reply.Body, request.IsImplicitGrant) }
            : reply.Body;
        context.Response.ExitJson(status, body, OAuth2Exit.NoStoreHeaders);
    }
}

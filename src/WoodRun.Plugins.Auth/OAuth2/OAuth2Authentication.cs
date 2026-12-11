using Microsoft.Extensions.Logging;
using WoodRun.Pdk.Consumers;
using WoodRun.Pdk.Context;

namespace WoodRun.Plugins.Auth.OAuth2;

internal sealed class OAuth2Authentication(OAuth2Config config, TimeProvider time, ILogger logger)
{
    private const string ScopeHeader = "X-Authenticated-Scope";
    private const string UserIdHeader = "X-Authenticated-UserId";
    private const int Unauthorized = 401;

    private readonly OAuth2AccessToken _accessToken = new(config);
    private readonly KeyValuePair<string, string>[] _missingHeaders = [new(OAuth2Challenge.Header, OAuth2Challenge.For(config.Realm))];
    private readonly KeyValuePair<string, string>[] _invalidHeaders = [new(OAuth2Challenge.Header, OAuth2Challenge.For(config.Realm, OAuth2Errors.InvalidToken, OAuth2Errors.TokenInvalid))];

    public async ValueTask AuthenticateAsync(PluginContext context, OAuth2Store store)
    {
        if (config.Anonymous is { } anonymous)
        {
            await AuthenticateOrAnonymousAsync(context, store, anonymous);
            return;
        }

        switch (await TryAuthenticateAsync(context, store))
        {
            case OAuth2AuthenticationResult.MissingToken:
                context.Response.ExitJson(Unauthorized, OAuth2Errors.Create(OAuth2Errors.InvalidRequest, OAuth2Errors.TokenMissing), _missingHeaders);
                break;
            case OAuth2AuthenticationResult.InvalidToken:
                context.Response.ExitJson(Unauthorized, OAuth2Errors.Create(OAuth2Errors.InvalidToken, OAuth2Errors.TokenInvalid), _invalidHeaders);
                break;
        }
    }

    private async ValueTask AuthenticateOrAnonymousAsync(PluginContext context, OAuth2Store store, string anonymous)
    {
        if (context.Client.Credential is not null)
        {
            context.ServiceRequest.ClearHeader(ScopeHeader);
            context.ServiceRequest.ClearHeader(UserIdHeader);
            return;
        }

        if (await TryAuthenticateAsync(context, store) is OAuth2AuthenticationResult.MissingToken or OAuth2AuthenticationResult.InvalidToken)
        {
            ApplyAnonymous(context, anonymous);
        }
    }

    private async ValueTask<OAuth2AuthenticationResult> TryAuthenticateAsync(PluginContext context, OAuth2Store store)
    {
        if (await _accessToken.ParseAsync(context) is not { Length: > 0 } accessToken)
        {
            return OAuth2AuthenticationResult.MissingToken;
        }

        var token = await store.TokenByAccessTokenAsync(accessToken);
        if (token is not null && !config.GlobalCredentials)
        {
            if (!token.HasService)
            {
                ExitGlobalToken(context);
                return OAuth2AuthenticationResult.Exited;
            }

            token = token.ServiceId == CurrentServiceId(context) ? token : null;
        }

        if (token is null || !IsUsable(context, token))
        {
            return OAuth2AuthenticationResult.InvalidToken;
        }

        var client = await store.ClientByIdAsync(token.CredentialId!) ?? throw new InvalidOperationException("attempt to index local 'credential' (a nil value)");
        var consumer = client.ConsumerId is { } consumerId ? context.Client.LoadConsumer(consumerId) : null;
        SetConsumer(context, consumer, client, token);
        return OAuth2AuthenticationResult.Authenticated;
    }

    private bool IsUsable(PluginContext context, OAuth2Token token)
    {
        if ((token.ServiceId is not null && CurrentServiceId(context) != token.ServiceId) || (token.ServiceId is null && !config.GlobalCredentials))
        {
            return false;
        }

        return token.ExpiresIn <= 0 || (time.GetUtcNow().ToUnixTimeMilliseconds() / 1000.0) - token.CreatedAt <= token.ExpiresIn;
    }

    private void ExitGlobalToken(PluginContext context) =>
        context.Response.ExitJson(Unauthorized, OAuth2Errors.Create(OAuth2Errors.InvalidToken, OAuth2Errors.GlobalTokenOnLocalPlugin), _invalidHeaders);

    private void ApplyAnonymous(PluginContext context, string anonymous)
    {
        if (context.Client.LoadConsumer(anonymous, searchByUsername: true) is not { } consumer)
        {
            OAuth2Log.AnonymousMissing(logger, anonymous);
            context.Response.Error(500, "anonymous consumer " + anonymous + " is configured but doesn't exist");
            return;
        }

        SetConsumer(context, consumer, null, null);
    }

    private static string CurrentServiceId(PluginContext context) =>
        context.Service?.Id ?? throw new InvalidOperationException("attempt to index a nil value");

    private static void SetConsumer(PluginContext context, Core.Entities.Consumer? consumer, OAuth2Client? client, OAuth2Token? token)
    {
        ConsumerHeaders.Authenticate(context, consumer, client?.Credential, client?.ClientId);
        SetOrClear(context, ScopeHeader, token?.Scope);
        SetOrClear(context, UserIdHeader, token?.AuthenticatedUserId);
    }

    private static void SetOrClear(PluginContext context, string name, string? value)
    {
        if (value is null)
        {
            context.ServiceRequest.ClearHeader(name);
            return;
        }

        context.ServiceRequest.SetHeader(name, value);
    }
}

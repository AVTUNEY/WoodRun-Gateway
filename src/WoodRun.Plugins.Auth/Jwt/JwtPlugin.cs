using WoodRun.Pdk.Consumers;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Plugins;
using WoodRun.Plugins.Auth.KeyAuth;

namespace WoodRun.Plugins.Auth.Jwt;

internal sealed class JwtPlugin(JwtConfig config, JwtSecrets secrets, TimeProvider time) : IPluginHandler, IAccessPhase
{
    private const string TokenKey = "authenticated_jwt_token";

    private readonly JwtAuthenticator _authenticator = new(config, secrets, time);

    public ValueTask AccessAsync(PluginContext context)
    {
        if (!config.RunOnPreflight && context.Request.Method == "OPTIONS")
        {
            return ValueTask.CompletedTask;
        }

        if (config.Anonymous is { } anonymous)
        {
            if (context.Client.Credential is null && Authenticate(context) is not null)
            {
                AnonymousConsumer.Apply(context, anonymous);
            }

            return ValueTask.CompletedTask;
        }

        if (Authenticate(context) is { } failure)
        {
            context.Response.ExitJson(401, failure.Body, failure.WwwAuthenticate is { } header ? [new("WWW-Authenticate", header)] : null);
        }

        return ValueTask.CompletedTask;
    }

    private JwtFailure? Authenticate(PluginContext context)
    {
        var (secret, token, failure) = _authenticator.Authenticate(context);
        if (failure is not null)
        {
            return failure;
        }

        var consumerId = secret!.Credential.ConsumerId;
        if (consumerId is null || context.Client.LoadConsumer(consumerId, searchByUsername: true) is not { } consumer)
        {
            return JwtFailure.Message($"Could not find consumer for '{config.KeyClaimName}={secret.Key}'", null);
        }

        ConsumerHeaders.Authenticate(context, consumer, secret.Credential, secret.Key);
        context.Shared[TokenKey] = token;
        return null;
    }
}
